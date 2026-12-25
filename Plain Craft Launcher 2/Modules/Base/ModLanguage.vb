Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Reflection
Imports Newtonsoft.Json.Linq

''' <summary>
''' 多语言支持。
''' 语言文件为 JSON，格式固定为 {"键": "内容"}。
''' 内置语言文件嵌入在程序资源中（Resources/Lang/，结构与语言包一致：Lang/definition_language.json + Lang/lang/*.json），优先级最低。
''' 语言包为 ZIP 文件，放在程序目录的 Language 文件夹中，ZIP 内部结构：
'''   lang/                       （存放各语言文件）
'''   ├─ zh_cn.json               （文件名自定义，在 definition_language.json 中指定）
'''   └─ ...
'''   definition_language.json    （定义语种及该语种使用 lang 中的哪个文件）
''' 加载规则（优先级从低到高）：
'''   1. 内置语言文件最先加载；
'''   2. 各语言包按用户调整的顺序依次加载：语言文件已存在（内置或其他包）时，以包里的键值覆盖合并；
'''      不存在时作为新语言添加；
'''   3. 若某语言包只有定义文件没有语言文件，则按定义中的 file 名到其他语言包与内置文件中查找对应内容。
''' 顺序可像 MC 资源包一样调整：靠后的包覆盖靠前的同名键值。
''' </summary>
Public Module ModLanguage

    ''' <summary>一项语言定义。</summary>
    Public Class LanguageItem
        ''' <summary>语言代码，如 zh_cn。</summary>
        Public ReadOnly Code As String
        ''' <summary>中文名称，如 中文（简体）。</summary>
        Public ReadOnly Name As String
        ''' <summary>英文名称。</summary>
        Public ReadOnly EnglishName As String
        ''' <summary>适用地区。</summary>
        Public ReadOnly Region As String
        ''' <summary>该语言使用的语言文件名。</summary>
        Public ReadOnly FileName As String
        ''' <summary>是否来自内置定义。</summary>
        Public ReadOnly IsBuiltIn As Boolean
        ''' <summary>定义来源的显示名：内置 或 语言包 ZIP 文件名。</summary>
        Public ReadOnly SourceName As String

        Public Sub New(Code As String, Name As String, EnglishName As String, Region As String, FileName As String, IsBuiltIn As Boolean, SourceName As String)
            Me.Code = Code
            Me.Name = Name
            Me.EnglishName = EnglishName
            Me.Region = Region
            Me.FileName = FileName
            Me.IsBuiltIn = IsBuiltIn
            Me.SourceName = SourceName
        End Sub
    End Class

    ''' <summary>一个语言包（Language 文件夹下的一个 ZIP 文件）。</summary>
    Public Class LanguagePack
        ''' <summary>ZIP 文件名（不含路径），如 我的世界汉化包.zip。</summary>
        Public ReadOnly FileName As String
        ''' <summary>ZIP 完整路径。</summary>
        Public ReadOnly FilePath As String
        ''' <summary>包内是否包含 definition_language.json。</summary>
        Public ReadOnly HasDefinition As Boolean
        ''' <summary>包内定义的语种数量。</summary>
        Public ReadOnly DefinitionCount As Integer
        ''' <summary>包内语言文件（lang/*.json）的数量。</summary>
        Public ReadOnly LangFileCount As Integer

        Public Sub New(FileName As String, FilePath As String)
            Me.FileName = FileName
            Me.FilePath = FilePath
            Try
                Using Archive As ZipArchive = ZipFile.OpenRead(FilePath)
                    Dim DefEntry As ZipArchiveEntry = FindZipEntry(Archive, "definition_language.json")
                    HasDefinition = DefEntry IsNot Nothing
                    If DefEntry IsNot Nothing Then
                        Try
                            Using Stream As Stream = DefEntry.Open()
                                Using Reader As New StreamReader(Stream, System.Text.Encoding.UTF8)
                                    DefinitionCount = ParseDefinitions(Reader.ReadToEnd(), False, FileName).Count
                                End Using
                            End Using
                        Catch ex As Exception
                            Logger.Warn(ex, $"解析语言包定义失败：{FilePath}")
                        End Try
                    End If
                    Dim Names As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    For Each Entry As ZipArchiveEntry In Archive.Entries
                        Dim LangName As String = GetLangFileName(Entry)
                        If LangName <> "" Then Names.Add(LangName)
                    Next
                    LangFileCount = Names.Count
                End Using
            Catch ex As Exception
                Logger.Warn(ex, $"读取语言包失败：{FilePath}")
            End Try
        End Sub
    End Class

    ''' <summary>语言包所在文件夹（程序目录下的 Language 文件夹）。</summary>
    Public ReadOnly Property LanguageFolder As String
        Get
            Return Paths.Base & "Language\"
        End Get
    End Property

    ''' <summary>当前语言代码。</summary>
    Public CurrentCode As String = "zh_cn"

    ''' <summary>所有可用语言的定义（内置 + 各语言包，按加载顺序合并）。</summary>
    Public Definitions As List(Of LanguageItem) = New List(Of LanguageItem)

    ''' <summary>已加载的语言包，按合并顺序（低优先级 → 高优先级）排列。</summary>
    Public Packs As List(Of LanguagePack) = New List(Of LanguagePack)

    ''' <summary>当前语言的键值表。</summary>
    Private CurrentTable As Dictionary(Of String, String) = New Dictionary(Of String, String)

    ''' <summary>回退语言（简体中文）的键值表。</summary>
    Private FallbackTable As Dictionary(Of String, String) = New Dictionary(Of String, String)


    ''' <summary>
    ''' 初始化多语言。会扫描语言包、合并语言定义、加载语言文件，并根据设置或系统语言确定当前语言。
    ''' 应在 MeloongCore.Main.Init 之后、创建任何窗口之前调用。
    ''' </summary>
    Public Sub Load()
        Try
            LoadPacks()
            LoadDefinitions()
            ' 加载简体中文作为回退
            FallbackTable = BuildLanguageTable("zh_cn")
            ' 确定目标语言
            Dim Target As String = Settings.Get(Of String)("UiLanguage")
            If String.IsNullOrWhiteSpace(Target) OrElse Target = "auto" Then Target = DetectSystemCode()
            SetLanguage(Target)
        Catch ex As Exception
            Logger.Warn(ex, "多语言初始化失败")
        End Try
    End Sub

#Region "语言包扫描与顺序"

    ''' <summary>
    ''' 扫描 Language 文件夹下的 ZIP 语言包并按已保存的顺序排列。
    ''' Packs 按合并顺序（低优先级 → 高优先级）排列；新发现的包追加到末尾（最低优先级）。
    ''' </summary>
    Public Sub LoadPacks()
        Packs = New List(Of LanguagePack)
        Dim Folder As String = LanguageFolder
        If Not Directory.Exists(Folder) Then Return
        ' 1. 收集所有合法的 ZIP 语言包（按文件名排序，保证确定性）
        Dim All As New List(Of LanguagePack)
        For Each FilePath As String In Directory.GetFiles(Folder, "*.zip")
            Try
                Dim Pack As New LanguagePack(Path.GetFileName(FilePath), FilePath)
                If Pack.HasDefinition OrElse Pack.LangFileCount > 0 Then All.Add(Pack)
            Catch ex As Exception
                Logger.Warn(ex, $"加载语言包失败：{FilePath}")
            End Try
        Next
        All.Sort(Function(a, b) String.Compare(a.FileName, b.FileName, StringComparison.OrdinalIgnoreCase))
        ' 2. 按已保存顺序排列。已保存顺序为 UI 顺序（索引 0 = 最高优先级），反向遍历即得低 → 高
        Dim SavedOrder As List(Of String) = GetSavedPackOrder()
        Dim Added As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For i As Integer = SavedOrder.Count - 1 To 0 Step -1
            Dim Name As String = SavedOrder(i)
            Dim Pack As LanguagePack = All.FirstOrDefault(Function(p) String.Equals(p.FileName, Name, StringComparison.OrdinalIgnoreCase))
            If Pack IsNot Nothing AndAlso Not Added.Contains(Pack.FileName) Then
                Packs.Add(Pack)
                Added.Add(Pack.FileName)
            End If
        Next
        ' 3. 新发现的包追加到末尾（最低优先级）
        For Each Pack As LanguagePack In All
            If Not Added.Contains(Pack.FileName) Then
                Packs.Add(Pack)
                Added.Add(Pack.FileName)
            End If
        Next
    End Sub

    ''' <summary>返回语言包顺序（UI 顺序：索引 0 = 最高优先级，列表最上方）。</summary>
    Public Function GetPackOrder() As List(Of String)
        Dim Result As New List(Of String)
        For i As Integer = Packs.Count - 1 To 0 Step -1
            Result.Add(Packs(i).FileName)
        Next
        Return Result
    End Function

    ''' <summary>设置语言包顺序（UI 顺序：索引 0 = 最高优先级），保存后立即重新加载。</summary>
    Public Sub SetPackOrder(Order As List(Of String))
        Dim Arr As New JArray
        For Each Name As String In Order
            Arr.Add(Name)
        Next
        Settings.Set("LanguagePackOrder", Arr.ToString())
        Load()
    End Sub

    ''' <summary>读取已保存的语言包顺序（UI 顺序：索引 0 = 最高优先级）。</summary>
    Private Function GetSavedPackOrder() As List(Of String)
        Dim Result As New List(Of String)
        Try
            Dim Raw As String = Settings.Get(Of String)("LanguagePackOrder")
            If String.IsNullOrWhiteSpace(Raw) Then Return Result
            Dim Arr As JArray = TryCast(JToken.Parse(Raw), JArray)
            If Arr Is Nothing Then Return Result
            For Each Token As JToken In Arr
                Dim Name As String = If(Token?.ToString(), "")
                If Not String.IsNullOrWhiteSpace(Name) AndAlso Not Result.Contains(Name) Then Result.Add(Name)
            Next
        Catch ex As Exception
            Logger.Warn(ex, "读取语言包顺序失败")
        End Try
        Return Result
    End Function

    ''' <summary>根据 ZIP 文件名获取语言包；不存在时返回 Nothing。</summary>
    Public Function GetPack(FileName As String) As LanguagePack
        Return Packs.FirstOrDefault(Function(p) String.Equals(p.FileName, FileName, StringComparison.OrdinalIgnoreCase))
    End Function

#End Region

#Region "语言定义与内容加载"

    ''' <summary>
    ''' 重新合并语言定义（内置 + 各语言包）。
    ''' 合并顺序：内置最先；各包按低 → 高优先级依次合并，同名语种的定义由高优先级者覆盖，
    ''' 新语种则追加（对应加载规则 2）。
    ''' </summary>
    Public Sub LoadDefinitions()
        Definitions = New List(Of LanguageItem)
        ' 内置定义
        For Each Item As LanguageItem In ParseDefinitions(ReadEmbeddedText("Resources.Lang.definition_language.json"), True, Lang("Modules.Base.ModLanguage.008"))
            Definitions.Add(Item)
        Next
        ' 各语言包定义（Packs 已按低 → 高优先级排列，高优先级覆盖同名语种）
        For Each Pack As LanguagePack In Packs
            Dim Text As String = ReadPackText(Pack, "definition_language.json")
            If String.IsNullOrWhiteSpace(Text) Then Continue For
            For Each Item As LanguageItem In ParseDefinitions(Text, False, Pack.FileName)
                Dim Index As Integer = Definitions.FindIndex(Function(d) d.Code = Item.Code)
                If Index >= 0 Then Definitions(Index) = Item Else Definitions.Add(Item)
            Next
        Next
    End Sub

    ''' <summary>解析语言定义 JSON 文本。</summary>
    Private Function ParseDefinitions(Text As String, IsBuiltIn As Boolean, SourceName As String) As List(Of LanguageItem)
        Dim Result As New List(Of LanguageItem)
        If String.IsNullOrWhiteSpace(Text) Then Return Result
        Dim Obj As JObject = JObject.Parse(Text)
        For Each Prop As JProperty In Obj.Properties()
            Dim Code As String = Prop.Name
            Dim Info As JObject = TryCast(Prop.Value, JObject)
            If Info Is Nothing Then Continue For
            Dim Name As String = If(Info("name")?.ToString(), "")
            Dim EnglishName As String = If(Info("englishName")?.ToString(), "")
            Dim Region As String = If(Info("region")?.ToString(), "")
            Dim FileName As String = If(Info("file")?.ToString(), "")
            If Name = "" OrElse FileName = "" Then Continue For
            Result.Add(New LanguageItem(Code, Name, EnglishName, Region, FileName, IsBuiltIn, SourceName))
        Next
        Return Result
    End Function

    ''' <summary>切换到指定语言（只影响界面文字，不影响语言定义列表）。</summary>
    Public Sub SetLanguage(Code As String)
        If GetDefinition(Code) Is Nothing Then Code = "zh_cn"
        CurrentCode = Code
        CurrentTable = BuildLanguageTable(Code)
    End Sub

    ''' <summary>
    ''' 构建某语言的键值表（对应三条加载规则）：
    ''' 先加载内置语言文件；再按低 → 高优先级遍历各语言包，
    ''' 包内有对应语言文件时以其键值合并覆盖（规则 1），没有该文件时不影响；
    ''' 语言文件名取自最终定义，因此只有定义没有语言文件的包也会在其他包或内置文件中找到内容（规则 3）。
    ''' </summary>
    Private Function BuildLanguageTable(Code As String) As Dictionary(Of String, String)
        Dim Def As LanguageItem = GetDefinition(Code)
        If Def Is Nothing Then Return New Dictionary(Of String, String)
        Dim Result As New Dictionary(Of String, String)
        ' 内置语言文件（最低优先级）
        Dim BuiltInText As String = ReadEmbeddedText("Resources.Lang.lang." & Def.FileName)
        If Not String.IsNullOrWhiteSpace(BuiltInText) Then MergeTable(Result, ParseLanguageText(BuiltInText))
        ' 各语言包（Packs 已按低 → 高优先级排列，高优先级覆盖低优先级的同名键）
        For Each Pack As LanguagePack In Packs
            Dim PackText As String = ReadPackText(Pack, "lang/" & Def.FileName)
            If Not String.IsNullOrWhiteSpace(PackText) Then MergeTable(Result, ParseLanguageText(PackText))
        Next
        Return Result
    End Function

    ''' <summary>解析语言文件 JSON 文本为键值表（同时解码 XML 实体）。</summary>
    Private Function ParseLanguageText(Text As String) As Dictionary(Of String, String)
        Dim Result As New Dictionary(Of String, String)
        If String.IsNullOrWhiteSpace(Text) Then Return Result
        Dim Obj As JObject = JObject.Parse(Text)
        For Each Prop As JProperty In Obj.Properties()
            Result(Prop.Name) = DecodeXamlEntities(If(Prop.Value?.ToString(), ""))
        Next
        Return Result
    End Function

    ''' <summary>
    ''' 解码 XAML/XML 实体（如 &amp;#xa;、&amp;quot;）。
    ''' 语言内容经 Markup Extension 直接返回，不经过 XAML 解析器，
    ''' 因此需在此解码，以兼容语言文件中保留 XML 实体写法的内容。
    ''' </summary>
    Private Function DecodeXamlEntities(Text As String) As String
        If String.IsNullOrEmpty(Text) OrElse Not Text.Contains("&"c) Then Return Text
        Return System.Text.RegularExpressions.Regex.Replace(Text, "&(#x[0-9A-Fa-f]+|#[0-9]+|[A-Za-z]+);",
            Function(M As System.Text.RegularExpressions.Match) As String
                Dim Body As String = M.Groups(1).Value
                Try
                    If Body.StartsWith("#x", StringComparison.OrdinalIgnoreCase) Then
                        Return ChrW(Convert.ToInt32(Body.Substring(2), 16))
                    ElseIf Body.StartsWith("#") Then
                        Return ChrW(Integer.Parse(Body.Substring(1)))
                    End If
                    Select Case Body
                        Case "quot" : Return """"
                        Case "lt" : Return "<"
                        Case "gt" : Return ">"
                        Case "amp" : Return "&"
                    End Select
                Catch ex As Exception
                End Try
                Return M.Value
            End Function)
    End Function

    ''' <summary>将来源表合并进目标表（覆盖同名键）。</summary>
    Private Sub MergeTable(Target As Dictionary(Of String, String), Source As Dictionary(Of String, String))
        For Each Pair In Source
            Target(Pair.Key) = Pair.Value
        Next
    End Sub

    ''' <summary>获取某键值在当前语言下的内容；当前语言缺失时回退到简体中文，仍缺失时返回键本身。</summary>
    Public Function Lang(Key As String) As String
        If Key Is Nothing Then Return ""
        Dim Result As String = Nothing
        If CurrentTable.TryGetValue(Key, Result) Then Return Result
        If FallbackTable.TryGetValue(Key, Result) Then Return Result
        Return Key
    End Function

    ''' <summary>获取语言定义；不存在时返回 Nothing。</summary>
    Public Function GetDefinition(Code As String) As LanguageItem
        If Code Is Nothing Then Return Nothing
        Return Definitions.FirstOrDefault(Function(d) d.Code = Code)
    End Function

#End Region

#Region "ZIP 读取"

    ''' <summary>在 ZIP 中查找条目：优先匹配根目录，其次匹配包内子文件夹下的同名文件。</summary>
    Friend Function FindZipEntry(Archive As ZipArchive, EntryName As String) As ZipArchiveEntry
        For Each Entry As ZipArchiveEntry In Archive.Entries
            If String.Equals(Entry.FullName.Replace("\"c, "/"c), EntryName, StringComparison.OrdinalIgnoreCase) Then Return Entry
        Next
        Dim Candidates As List(Of ZipArchiveEntry) = Archive.Entries.Where(
            Function(e) e.FullName.Replace("\"c, "/"c).EndsWith("/" & EntryName, StringComparison.OrdinalIgnoreCase)).
            OrderBy(Function(e) e.FullName.Length).ToList()
        If Candidates.Any() Then Return Candidates(0)
        Return Nothing
    End Function

    ''' <summary>
    ''' 返回条目对应的语言文件名（形如 lang/xxx.json 的条目，兼容包内多一层文件夹的情况）；
    ''' 不是语言文件时返回空字符串。
    ''' </summary>
    Friend Function GetLangFileName(Entry As ZipArchiveEntry) As String
        Dim Parts As String() = Entry.FullName.Replace("\"c, "/"c).Split("/"c)
        If Parts.Length < 2 Then Return ""
        If Not String.Equals(Parts(Parts.Length - 2), "lang", StringComparison.OrdinalIgnoreCase) Then Return ""
        Dim FileName As String = Parts(Parts.Length - 1)
        If Not FileName.ToLower().EndsWith(".json") Then Return ""
        If String.Equals(FileName, "definition_language.json", StringComparison.OrdinalIgnoreCase) Then Return ""
        Return FileName
    End Function

    ''' <summary>读取语言包 ZIP 中某个条目的文本内容，失败时返回空字符串。</summary>
    Private Function ReadPackText(Pack As LanguagePack, EntryName As String) As String
        Try
            Using Archive As ZipArchive = ZipFile.OpenRead(Pack.FilePath)
                Dim Entry As ZipArchiveEntry = FindZipEntry(Archive, EntryName)
                If Entry Is Nothing Then Return ""
                Using Stream As Stream = Entry.Open()
                    Using Reader As New StreamReader(Stream, System.Text.Encoding.UTF8)
                        Return Reader.ReadToEnd()
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Logger.Warn(ex, $"读取语言包内容失败：{Pack.FileName} / {EntryName}")
            Return ""
        End Try
    End Function

#End Region

    ''' <summary>根据电脑的系统语言返回对应的语言代码；无法识别时返回简体中文。</summary>
    ''' <summary>检测系统语言，并校验结果在定义表中（对应语言已被移除时回退英文）。</summary>
    Public Function DetectSystemCode() As String
        Dim Code As String = DetectSystemCodeRaw()
        '系统语言可能对应定义表中已不存在的语言（如裁剪后的 en_gb、de_de），此时回退到英文
        If GetDefinition(Code) Is Nothing Then Return "en_us"
        Return Code
    End Function

    Private Function DetectSystemCodeRaw() As String
        Try
            Dim Name As String = CultureInfo.CurrentUICulture.Name.ToLower()
            Select Case Name
                Case "zh-cn", "zh-sg", "zh-my", "zh-hans", "zh-hans-cn", "zh-hans-sg"
                    Return "zh_cn"
                Case "zh-hk", "zh-mo", "zh-hant-hk", "zh-hant-mo"
                    Return "zh_hk"
                Case "zh-tw", "zh-hant-tw", "zh-hant"
                    Return "zh_tw"
                Case "en-us"
                    Return "en_us"
                Case "en-gb"
                    Return "en_gb"
                Case "en"
                    Return "en_xx"
                Case Else
                    Select Case Name.Split("-"c)(0)
                        Case "de" : Return "de_de"
                        Case "fr" : Return "fr_fr"
                        Case "ru" : Return "ru_ru"
                        Case "pl" : Return "pl_pl"
                        Case "jv" : Return "jv_id"
                        Case "mn" : Return "mn_mn"
                        Case Else : Return "zh_cn"
                    End Select
            End Select
        Catch ex As Exception
            Logger.Warn(ex, "检测系统语言失败")
            Return "zh_cn"
        End Try
    End Function

    ''' <summary>读取嵌入资源文本，失败时返回空字符串。</summary>
    Private Function ReadEmbeddedText(ResourceName As String) As String
        Try
            Using Stream As Stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("PCL." & ResourceName)
                If Stream Is Nothing Then Return ""
                Using Reader As New StreamReader(Stream, System.Text.Encoding.UTF8)
                    Return Reader.ReadToEnd()
                End Using
            End Using
        Catch ex As Exception
            Logger.Warn(ex, $"读取语言资源失败：{ResourceName}")
            Return ""
        End Try
    End Function

End Module

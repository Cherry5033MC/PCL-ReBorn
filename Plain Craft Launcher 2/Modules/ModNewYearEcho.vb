Imports System.Globalization

''' <summary>一条新年回声洞留言。</summary>
Public Class NewYearEchoEntry
    ''' <summary>留言正文。</summary>
    Public Property Content As String = ""
    ''' <summary>留言者昵称，可能为空。</summary>
    Public Property Nickname As String = ""
    ''' <summary>留言时间，可能为空。</summary>
    Public Property Time As Date?
End Class

''' <summary>一次新年回声洞的加载结果。</summary>
Public Class NewYearEchoData
    ''' <summary>数据所属年份（即所迎接的新年）；0 表示接口未声明。</summary>
    Public Property Year As Integer
    ''' <summary>全部留言。</summary>
    Public Property Entries As New List(Of NewYearEchoEntry)
    ''' <summary>是否来自本地缓存。</summary>
    Public Property IsFromCache As Boolean
    ''' <summary>缓存保存时间，仅当 <see cref="IsFromCache"/> 为 True 时有效。</summary>
    Public Property CacheTime As Date
End Class

''' <summary>
''' 新年回声洞：每年 12 月 31 日 23:00 开启，次年 1 月 7 日 23:59:59 关闭。
''' <para/>留言内容来自 <see cref="DataUrl"/>，由社区自行上传维护。
''' </summary>
Public Module ModNewYearEcho

#Region "常量"

    ''' <summary>回声洞数据地址。</summary>
    Public Const DataUrl As String = "https://newyear.pcl-reborn.cc.cd/newyear.json"

    ''' <summary>
    ''' 是否检测开放时段。设为 False 时不检测时间，任何时候都视为开放（调试用）。
    ''' </summary>
    Public CheckOpenTime As Boolean = False

    ''' <summary>开放时段内本地缓存的有效时长（分钟）；超过后重新联网拉取。</summary>
    Friend Const CacheValidMinutes As Integer = 10

    ''' <summary>单次响应允许的最大字符数，避免异常数据撑爆内存。</summary>
    Private Const MaxPayloadLength As Integer = 4 * 1024 * 1024

    ''' <summary>本地缓存文件路径。</summary>
    Public ReadOnly Property CachePath As String
        Get
            Return PathTemp & "Cache\NewYearEcho.json"
        End Get
    End Property

#End Region

#Region "开放时段"

    ''' <summary>
    ''' 获取指定时刻所处的回声洞年份（即所迎接的新年）。
    ''' <para/>不在开放时段内时返回 0。
    ''' <para/>开放时段为 12 月 31 日 23:00:00 至次年 1 月 7 日 23:59:59。
    ''' <para/><see cref="CheckOpenTime"/> 为 False 时不检测时间：12 月视为迎接下一年，其余月份视为当年。
    ''' </summary>
    Public Function GetEchoYear(TimePoint As Date) As Integer
        If Not CheckOpenTime Then Return If(TimePoint.Month = 12, TimePoint.Year + 1, TimePoint.Year)
        If TimePoint.Month = 12 AndAlso TimePoint.Day = 31 AndAlso TimePoint.Hour >= 23 Then Return TimePoint.Year + 1
        If TimePoint.Month = 1 AndAlso TimePoint.Day <= 7 Then Return TimePoint.Year
        Return 0
    End Function

    ''' <summary>获取某年份回声洞的开启时刻。</summary>
    Public Function GetOpenTime(Year As Integer) As Date
        Return New Date(Year - 1, 12, 31, 23, 0, 0)
    End Function

    ''' <summary>获取某年份回声洞的关闭时刻（该时刻起不再开放）。</summary>
    Public Function GetCloseTime(Year As Integer) As Date
        Return New Date(Year, 1, 8, 0, 0, 0)
    End Function

    ''' <summary>获取下一次开启的时刻。</summary>
    Public Function GetNextOpenTime(TimePoint As Date) As Date
        Dim ThisYear As New Date(TimePoint.Year, 12, 31, 23, 0, 0)
        If TimePoint < ThisYear Then Return ThisYear
        Return New Date(TimePoint.Year + 1, 12, 31, 23, 0, 0)
    End Function

    ''' <summary>把时长格式化为「x 天 x 小时」这类可读文本，最多保留两级单位。</summary>
    Public Function FormatSpan(Span As TimeSpan) As String
        If Span <= TimeSpan.Zero Then Return "0 秒"
        Dim Parts As New List(Of String)
        If Span.Days > 0 Then Parts.Add($"{Span.Days} 天")
        If Span.Hours > 0 Then Parts.Add($"{Span.Hours} 小时")
        If Span.Days = 0 AndAlso Span.Minutes > 0 Then Parts.Add($"{Span.Minutes} 分钟")
        If Parts.Count = 0 Then Parts.Add($"{Math.Max(1, CInt(Math.Ceiling(Span.TotalSeconds)))} 秒")
        If Parts.Count > 2 Then Parts = Parts.Take(2).ToList()
        Return String.Join(" ", Parts)
    End Function

#End Region

#Region "加载"

    ''' <summary>
    ''' 加载指定年份的回声洞数据，需在后台线程调用。
    ''' </summary>
    ''' <param name="Year">目标年份，应由 <see cref="GetEchoYear"/> 得到。</param>
    ''' <param name="ForceRefresh">为 True 时忽略缓存，强制联网拉取。</param>
    Public Function LoadData(Year As Integer, Optional ForceRefresh As Boolean = False) As NewYearEchoData
        Dim Cached As NewYearEchoData = Nothing
        If Not ForceRefresh Then
            Cached = ReadCache(Year)
            If Cached IsNot Nothing AndAlso Date.Now - Cached.CacheTime < TimeSpan.FromMinutes(CacheValidMinutes) Then
                Logger.Info($"使用新年回声洞缓存（{Cached.Entries.Count} 条，{Cached.CacheTime:HH:mm:ss}）")
                Return Cached
            End If
        End If
        Try
            Dim Raw As String = NetRequestByClientRetry(DataUrl, Accept:="application/json", RequireJson:=True)
            If Raw Is Nothing Then Throw New Exception("回声洞接口未返回内容")
            If Raw.Length > MaxPayloadLength Then Throw New Exception($"回声洞数据过大（{Raw.Length} 字符）")
            Dim ParsedYear As Integer = 0
            Dim Entries As List(Of NewYearEchoEntry) = ParsePayload(Raw.DeserializeJson(), ParsedYear)
            If Entries Is Nothing Then Throw New Exception("回声洞数据格式无法识别")
            '接口若声明了年份，必须与当前时段一致，否则视为无效数据，避免跨年串档
            '关闭时间检测时不校验年份，直接采用数据声明的年份
            If ParsedYear <> 0 AndAlso ParsedYear <> Year Then
                If CheckOpenTime Then Throw New Exception($"回声洞数据年份不匹配（数据 {ParsedYear}，当前 {Year}）")
                Year = ParsedYear
            End If
            Dim Result As New NewYearEchoData With {
                .Year = If(ParsedYear = 0, Year, ParsedYear),
                .Entries = Entries,
                .IsFromCache = False,
                .CacheTime = Date.Now
            }
            Logger.Info($"新年回声洞加载完成，共 {Entries.Count} 条留言")
            WriteCache(Year, Result)
            Return Result
        Catch ex As Exception
            ex.ThrowIfCanceled()
            Logger.Warn(ex, "联网加载新年回声洞失败")
            '回退到本地缓存；年份不匹配的缓存已在 ReadCache 中排除
            If Cached IsNot Nothing Then
                Logger.Info("联网失败，改用新年回声洞本地缓存")
                Return Cached
            End If
            Throw
        End Try
    End Function

#End Region

#Region "解析"

    ''' <summary>
    ''' 解析回声洞数据。顶层可以是数组，也可以是含数组字段的对象。
    ''' </summary>
    ''' <param name="ParsedYear">输出数据声明的年份，未声明时为 0。</param>
    ''' <returns>留言列表；格式无法识别时返回 Nothing。</returns>
    Private Function ParsePayload(Json As JToken, ByRef ParsedYear As Integer) As List(Of NewYearEchoEntry)
        ParsedYear = 0
        If Json Is Nothing Then Return Nothing
        Dim ArrayToken As JArray = Nothing
        If TypeOf Json Is JArray Then
            ArrayToken = CType(Json, JArray)
        ElseIf TypeOf Json Is JObject Then
            Dim Root = CType(Json, JObject)
            Dim YearText As String = JsonString(Root, "year", "Year")
            If YearText IsNot Nothing Then Integer.TryParse(YearText, ParsedYear)
            For Each Key In {"echoes", "list", "items", "messages", "data", "records", "content"}
                If TypeOf Root(Key) Is JArray Then
                    ArrayToken = CType(Root(Key), JArray)
                    Exit For
                End If
            Next
        End If
        If ArrayToken Is Nothing Then Return Nothing
        Dim Result As New List(Of NewYearEchoEntry)
        For Each Item As JToken In ArrayToken
            If TypeOf Item Is JValue Then
                '允许直接写成字符串数组
                Dim Value As String = Item.ToString.Trim
                If Value <> "" Then Result.Add(New NewYearEchoEntry With {.Content = Value})
            ElseIf TypeOf Item Is JObject Then
                Dim EntryObject = CType(Item, JObject)
                Dim Content As String = JsonString(EntryObject, "content", "text", "message", "msg", "body", "echo")
                If String.IsNullOrWhiteSpace(Content) Then Continue For
                Result.Add(New NewYearEchoEntry With {
                    .Content = Content,
                    .Nickname = JsonString(EntryObject, "nickname", "name", "nick", "user", "author", "from"),
                    .Time = ParseTime(JsonString(EntryObject, "time", "date", "created", "created_at", "at", "timestamp"))
                })
            End If
        Next
        Return Result
    End Function

    ''' <summary>从对象中取出第一个非空字符串字段；均不存在时返回 Nothing。</summary>
    Private Function JsonString(Obj As JObject, ParamArray Keys As String()) As String
        If Obj Is Nothing Then Return Nothing
        For Each Key In Keys
            Dim Token As JToken = Obj(Key)
            If Token Is Nothing OrElse Token.Type = JTokenType.Null Then Continue For
            Dim Value As String = Token.ToString.Trim
            If Value <> "" Then Return Value
        Next
        Return Nothing
    End Function

    ''' <summary>尝试解析时间字符串，兼容 ISO 8601 与 Unix 时间戳。</summary>
    Private Function ParseTime(Text As String) As Date?
        If String.IsNullOrWhiteSpace(Text) Then Return Nothing
        Dim Result As Date
        If Date.TryParse(Text, CultureInfo.InvariantCulture, DateTimeStyles.None, Result) Then Return Result
        Dim Number As Long
        If Not Long.TryParse(Text, Number) Then Return Nothing
        Try
            If Number > 1000000000000L Then Return DateTimeOffset.FromUnixTimeMilliseconds(Number).LocalDateTime
            If Number > 1000000000L Then Return DateTimeOffset.FromUnixTimeSeconds(Number).LocalDateTime
        Catch ex As Exception
            '超出范围的时间戳直接忽略
        End Try
        Return Nothing
    End Function

#End Region

#Region "缓存"

    ''' <summary>
    ''' 读取本地缓存；年份不匹配、文件缺失或解析失败时返回 Nothing。
    ''' </summary>
    Private Function ReadCache(Year As Integer) As NewYearEchoData
        Try
            Dim Text As String = FileUtils.TryReadAsString(CachePath)
            If String.IsNullOrWhiteSpace(Text) Then Return Nothing
            Dim Json As JToken = Text.DeserializeJson()
            If TypeOf Json IsNot JObject Then Return Nothing
            Dim Root = CType(Json, JObject)
            '年份标记必须与当前时段一致，否则不展示旧年份的内容；关闭时间检测时不校验
            Dim CachedYear As Integer
            If Not Integer.TryParse(If(JsonString(Root, "year"), ""), CachedYear) Then Return Nothing
            If CheckOpenTime AndAlso CachedYear <> Year Then
                Logger.Info($"新年回声洞缓存年份不匹配（缓存 {CachedYear}，当前 {Year}），已忽略")
                Return Nothing
            End If
            Dim Payload As JToken = Root("entries")
            If Payload Is Nothing Then Payload = Root("data")
            Dim IgnoredYear As Integer = 0
            Dim Entries As List(Of NewYearEchoEntry) = ParsePayload(Payload, IgnoredYear)
            If Entries Is Nothing Then Return Nothing
            Dim Saved As Date
            If Not Date.TryParse(If(JsonString(Root, "saved"), ""), Saved) Then Saved = Date.MinValue
            Return New NewYearEchoData With {
                .Year = CachedYear,
                .Entries = Entries,
                .IsFromCache = True,
                .CacheTime = Saved
            }
        Catch ex As Exception
            Logger.Warn(ex, "读取新年回声洞缓存失败")
            Return Nothing
        End Try
    End Function

    ''' <summary>写入本地缓存，并带上所属年份标记。</summary>
    Private Sub WriteCache(Year As Integer, Data As NewYearEchoData)
        Try
            Dim Entries As New JArray
            For Each Entry In Data.Entries
                Dim Item As New JObject
                Item("content") = Entry.Content
                If Not String.IsNullOrWhiteSpace(Entry.Nickname) Then Item("nickname") = Entry.Nickname
                If Entry.Time.HasValue Then Item("time") = Entry.Time.Value.ToString("yyyy-MM-dd HH:mm:ss")
                Entries.Add(Item)
            Next
            Dim Root As New JObject
            Root("year") = Year
            Root("saved") = Date.Now.ToString("yyyy-MM-dd HH:mm:ss")
            Root("entries") = Entries
            FileUtils.Write(CachePath, Root.ToString())
        Catch ex As Exception
            Logger.Warn(ex, "写入新年回声洞缓存失败")
        End Try
    End Sub

    ''' <summary>清空本地缓存。</summary>
    Public Sub ClearCache()
        Try
            If FileUtils.Exists(CachePath) Then FileUtils.Delete(CachePath)
        Catch ex As Exception
            Logger.Warn(ex, "清空新年回声洞缓存失败")
        End Try
    End Sub

#End Region

End Module

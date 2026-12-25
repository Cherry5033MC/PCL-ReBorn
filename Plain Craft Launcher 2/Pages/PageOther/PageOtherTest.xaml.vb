Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports Ookii.Dialogs.Wpf

Public Class PageOtherTest

    '今日人品

    ''' <summary>当天已测算的结果缓存，-1 代表未测算。</summary>
    Private Shared JrrpResult As Integer = -1
    ''' <summary>当前页面实例（若已打开），用于同步更新页面显示。</summary>
    Private Shared FrmInstance As PageOtherTest

    Public Sub New()
        InitializeComponent()
        FrmInstance = Me
    End Sub

    ''' <summary>
    ''' 计算并展示今日人品。同一天内多次测算结果相同。
    ''' </summary>
    Public Shared Sub Jrrp()
        If JrrpResult < 0 Then
            '以日期与用户名作为种子，确保同一天内结果稳定、不同人不同天结果不同
            Dim Seed As String = Now.ToString("yyyy-MM-dd") & "|" & Environment.UserName & "|PCL-ReBorn"
            Using Md5 As MD5 = MD5.Create()
                Dim Hash As Byte() = Md5.ComputeHash(Encoding.UTF8.GetBytes(Seed))
                '取前两个字节组合，映射到 0~100
                JrrpResult = CInt((CUInt(Hash(0)) Or (CUInt(Hash(1)) << 8)) Mod 101UI)
            End Using
        End If
        Dim Comment As String
        Select Case JrrpResult
            Case 0
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.001")
            Case 1 To 20
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.002")
            Case 21 To 40
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.003")
            Case 41 To 60
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.004")
            Case 61 To 80
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.005")
            Case 81 To 99
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.006")
            Case Else
                Comment = Lang("Pages.PageOther.PageOtherTest_xaml.007")
        End Select
        Dim Message As String = $"你今天的运气指数为 {JrrpResult} / 100。" & vbCrLf & Comment
        '若页面已打开，同步显示到页面上
        RunInUi(Sub()
                    Try
                        If FrmInstance IsNot Nothing AndAlso FrmInstance.LabJrrp IsNot Nothing Then
                            FrmInstance.LabJrrp.Text = $"今日人品：{JrrpResult} / 100 —— {Comment}"
                        End If
                    Catch ex As Exception
                        '页面尚未加载完成时忽略
                    End Try
                End Sub)
        MyMsgBox(Message, Lang("Pages.PageOther.PageOtherTest.001"))
    End Sub

    '自定义下载

    ''' <summary>
    ''' 新建自定义下载：向用户询问链接与保存位置，后台使用多线程下载引擎下载。
    ''' </summary>
    Public Shared Sub StartCustomDownload(Url As String, FileName As String, Optional Folder As String = Nothing)
        Try
            If String.IsNullOrWhiteSpace(Url) Then
                Url = MyMsgBoxInput(Lang("Modules.Base.ModNet.097"), Lang("Pages.PageOther.PageOtherTest_xaml.010"), HintText:=Lang("Pages.PageOther.PageOtherTest_xaml.011"))
                If String.IsNullOrWhiteSpace(Url) Then Return '用户取消
            End If
            Url = Url.Trim

            '根据链接推断文件名，并让用户确认
            If String.IsNullOrWhiteSpace(FileName) OrElse FileName = Lang("Modules.ModEvent.020") Then
                Try
                    FileName = Uri.UnescapeDataString(Url.BeforeLast("?").AfterLast("/"))
                Catch ex As Exception
                    FileName = ""
                End Try
                If String.IsNullOrWhiteSpace(FileName) OrElse FileName.Contains("?") OrElse FileName.Contains("=") Then
                    FileName = "PCL-Download-" & Now.ToString("HHmmss")
                End If
            End If
            Dim InputFileName As String = MyMsgBoxInput(Lang("Modules.Base.ModNet.097"), Lang("Pages.PageOther.PageOtherTest_xaml.012"), FileName)
            If String.IsNullOrWhiteSpace(InputFileName) Then Return '用户取消
            FileName = InputFileName

            '选择保存文件夹
            If String.IsNullOrWhiteSpace(Folder) Then
                RunInUiWait(Sub()
                                Dim Dialog As New VistaFolderBrowserDialog With {
                                    .Description = Lang("Pages.PageOther.PageOtherTest_xaml.013"),
                                    .ShowNewFolderButton = True
                                }
                                If Dialog.ShowDialog() = True Then Folder = Dialog.SelectedPath
                            End Sub)
                If String.IsNullOrWhiteSpace(Folder) Then Return '用户取消
            End If
            If Not Folder.EndsWithF("\", True) AndAlso Not Folder.EndsWithF("/", True) Then Folder &= "\"
            Dim LocalPath As String = Folder & FileName

            '重复任务检查
            Dim LoaderName As String = Lang("Pages.PageOther.PageOtherTest_xaml.014") & FileName
            If LoaderTaskbar.Any(Function(l) l.Name = LoaderName) Then
                Hint(Lang("Pages.PageOther.PageOtherTest_xaml.015"), HintType.Red)
                Return
            End If

            '启动下载并显示在任务栏中
            Hint($"已开始下载：{FileName}", HintType.Blue)
            RunInThread(Sub()
                            Try
                                Dim InnerLoader As New LoaderDownload(Lang("Pages.PageOther.PageOtherTest_xaml.017") & FileName, New List(Of NetFile) From {New NetFile({Url}, LocalPath)})
                                Dim Loader As New LoaderCombo(Of Integer)(LoaderName, New List(Of LoaderBase) From {InnerLoader})
                                Loader.OnStateChanged =
                                Sub(l As LoaderBase)
                                    If l.State = LoadState.Finished Then
                                        Hint($"下载完成：{LocalPath}", HintType.Green)
                                        '打开文件所在文件夹
                                        RunInUi(Sub() OpenExplorer(LocalPath))
                                        LoaderTaskbar.Remove(l)
                                    ElseIf l.State = LoadState.Failed Then
                                        Hint($"下载失败：{FileName}，详情请查看日志", HintType.Red)
                                        LoaderTaskbar.Remove(l)
                                    ElseIf l.State = LoadState.Canceled Then
                                        Hint($"下载已取消：{FileName}", HintType.Blue)
                                        LoaderTaskbar.Remove(l)
                                    End If
                                End Sub
                                Loader.Start()
                                LoaderTaskbarAdd(Loader)
                                FrmMain.BtnExtraDownload.ShowRefresh()
                                FrmMain.BtnExtraDownload.Ribble()
                            Catch ex As Exception
                                Logger.Error(ex, "自定义下载失败")
                            End Try
                        End Sub)
        Catch ex As Exception
            Logger.Error(ex, "开始自定义下载失败")
        End Try
    End Sub

    '页面按钮事件

    Private Sub BtnJrrp_Click(sender As Object, e As EventArgs) Handles BtnJrrp.Click
        Jrrp()
    End Sub

    Private Sub BtnCustomDownload_Click(sender As Object, e As EventArgs) Handles BtnCustomDownload.Click
        StartCustomDownload(Nothing, Nothing)
    End Sub

    '新年回声洞

    ''' <summary>是否已经成功展开过一次内容。</summary>
    Private EchoExpanded As Boolean = False
    ''' <summary>是否正在联网加载，避免重复发起请求。</summary>
    Private EchoLoading As Boolean = False
    ''' <summary>本次加载到的全部留言，用于在本地翻看。</summary>
    Private EchoEntries As New List(Of NewYearEchoEntry)
    ''' <summary>上一次显示的留言序号，-1 表示尚未显示。</summary>
    Private EchoLastIndex As Integer = -1
    ''' <summary>当前留言列表的获取时刻，用于判断是否需要重新联网。</summary>
    Private EchoDataTime As Date? = Nothing

    Private Sub InitEcho() Handles Me.Loaded
        UpdateEchoHint()
    End Sub

    ''' <summary>
    ''' 刷新卡片上的提示文字与按钮状态。
    ''' </summary>
    Private Sub UpdateEchoHint()
        Try
            LabEchoHint.Text = If(GetEchoYear(Date.Now) > 0,
                Lang("Pages.PageOther.PageOtherTest.007"), FormatEchoOpenNotice())
        Catch ex As Exception
            Logger.Warn(ex, "刷新新年回声洞提示失败")
        End Try
    End Sub

    ''' <summary>生成「尚未开放」的说明文字，包含具体时刻与倒计时。</summary>
    Private Function FormatEchoOpenNotice() As String
        Dim NextOpen As Date = GetNextOpenTime(Date.Now)
        Return Lang("Pages.PageOther.PageOtherTest_xaml.028").
            Replace("{0}", NextOpen.ToString("yyyy 年 M 月 d 日 HH:mm")).
            Replace("{1}", FormatSpan(NextOpen - Date.Now))
    End Function

    Private Sub BtnEchoShow_Click(sender As Object, e As EventArgs) Handles BtnEchoShow.Click
        '原地展开：收起引言行，露出内容区
        LabEchoHint.Visibility = Visibility.Collapsed
        PanEchoContent.Visibility = Visibility.Visible
        '第一次点击先用缓存热启动，之后每次点击都当作刷新，可以连续点
        LoadEcho(EchoExpanded)
    End Sub

    Private Sub BtnEchoRefresh_Click(sender As Object, e As EventArgs) Handles BtnEchoRefresh.Click
        If EchoLoading Then Return
        '已经加载过留言：先在本地换一条显示，连续点击也不会重复联网；
        '超过缓存有效时长后再重新联网，以拿到这期间新增的留言
        If EchoEntries.Count > 0 AndAlso EchoDataTime.HasValue AndAlso
            Date.Now - EchoDataTime.Value < TimeSpan.FromMinutes(CacheValidMinutes) Then
            ShowRandomEcho()
            Return
        End If
        LoadEcho(True)
    End Sub

    ''' <summary>随机显示一条留言，尽量避免与上一条相同。</summary>
    Private Sub ShowRandomEcho()
        If EchoEntries.Count = 0 Then Return
        Dim Index As Integer
        If EchoEntries.Count = 1 OrElse EchoLastIndex < 0 Then
            Index = RandomInteger(0, EchoEntries.Count - 1)
        Else
            Index = RandomInteger(0, EchoEntries.Count - 2)
            If Index >= EchoLastIndex Then Index += 1
        End If
        EchoLastIndex = Index
        PanEchoList.Children.Clear()
        PanEchoList.Children.Add(BuildEchoItem(EchoEntries(Index)))
    End Sub

    ''' <summary>
    ''' 在卡片内部展开回声洞内容；不在开放时段时展示开放时间说明。
    ''' </summary>
    Private Sub LoadEcho(ForceRefresh As Boolean)
        Dim Year As Integer = GetEchoYear(Date.Now)
        If Year = 0 Then
            '不在开放时段：不发起网络请求，只更新倒计时说明
            '保留「翻开看看」按钮，可以反复点击重新检查是否已到开放时间
            BtnEchoShow.Visibility = Visibility.Visible
            BtnEchoRefresh.Visibility = Visibility.Collapsed
            EchoEntries = New List(Of NewYearEchoEntry)
            EchoLastIndex = -1
            EchoDataTime = Nothing
            PanEchoList.Children.Clear()
            LabEchoSource.Text = FormatEchoOpenNotice()
            EchoExpanded = True
            Return
        End If
        If EchoLoading Then Return

        EchoLoading = True
        '开放后换成右上角的刷新按钮，可以连续点击刷新内容
        BtnEchoShow.Visibility = Visibility.Collapsed
        BtnEchoRefresh.Visibility = Visibility.Visible
        BtnEchoRefresh.IsEnabled = False
        PanEchoList.Children.Clear()
        LabEchoSource.Text = Lang("Pages.PageOther.PageOtherTest_xaml.025")

        RunInThread(
        Sub()
            Dim Data As NewYearEchoData = Nothing
            Dim LoadError As Exception = Nothing
            Try
                Data = LoadData(Year, ForceRefresh)
            Catch ex As Exception
                ex.ThrowIfCanceled()
                LoadError = ex
            End Try
            RunInUi(
            Sub()
                EchoLoading = False
                Try
                    BtnEchoRefresh.IsEnabled = True
                    If LoadError IsNot Nothing Then
                        Logger.Warn(LoadError, "加载新年回声洞失败")
                        ShowEchoMessage(Lang("Pages.PageOther.PageOtherTest_xaml.029"))
                        Return
                    End If
                    If Data Is Nothing OrElse Data.Entries.Count = 0 Then
                        ShowEchoMessage(Lang("Pages.PageOther.PageOtherTest_xaml.027"))
                        Return
                    End If
                    RenderEcho(Data)
                Catch ex As Exception
                    Logger.Warn(ex, "显示新年回声洞失败")
                    ShowEchoMessage(Lang("Pages.PageOther.PageOtherTest_xaml.029"))
                Finally
                    EchoExpanded = True
                End Try
            End Sub)
        End Sub)
    End Sub

    ''' <summary>在内容区显示一句提示，并清空回声列表。</summary>
    Private Sub ShowEchoMessage(Message As String, Optional Source As String = Nothing)
        EchoEntries = New List(Of NewYearEchoEntry)
        EchoLastIndex = -1
        EchoDataTime = Nothing
        PanEchoList.Children.Clear()
        LabEchoSource.Text = If(Source, "")
        Dim Tip As New TextBlock With {
            .Text = Message,
            .TextWrapping = TextWrapping.Wrap,
            .FontSize = 13,
            .Margin = New Thickness(0, 2, 0, 0)
        }
        Tip.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        PanEchoList.Children.Add(Tip)
    End Sub

    ''' <summary>记录留言列表，并在内容区显示其中一条。</summary>
    Private Sub RenderEcho(Data As NewYearEchoData)
        EchoEntries = Data.Entries
        EchoLastIndex = -1
        EchoDataTime = If(Data.CacheTime > Date.MinValue, Data.CacheTime, Date.Now)
        Dim Source As String = Lang("Pages.PageOther.PageOtherTest_xaml.026").
            Replace("{0}", Data.Entries.Count.ToString).
            Replace("{1}", Data.Year.ToString)
        If Data.IsFromCache AndAlso Data.CacheTime > Date.MinValue Then
            Source &= Lang("Pages.PageOther.PageOtherTest_xaml.031").Replace("{0}", Data.CacheTime.ToString("HH:mm"))
        End If
        LabEchoSource.Text = Source
        ShowRandomEcho()
    End Sub

    ''' <summary>构建单条回声的显示控件。</summary>
    Private Function BuildEchoItem(EchoEntry As NewYearEchoEntry) As FrameworkElement
        Dim Body As New TextBlock With {
            .Text = EchoEntry.Content,
            .TextWrapping = TextWrapping.Wrap,
            .FontSize = 13,
            .LineHeight = 20,
            .LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        }
        Body.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")

        Dim Nickname As String = If(String.IsNullOrWhiteSpace(EchoEntry.Nickname),
            Lang("Pages.PageOther.PageOtherTest_xaml.030"), EchoEntry.Nickname.Trim)
        Dim TimeText As String = If(EchoEntry.Time.HasValue, EchoEntry.Time.Value.ToString("MM-dd HH:mm"), "")
        Dim Signature As New TextBlock With {
            .Text = "—— " & Nickname & If(TimeText = "", "", "  " & TimeText),
            .FontSize = 11.5,
            .TextWrapping = TextWrapping.Wrap,
            .HorizontalAlignment = HorizontalAlignment.Right,
            .Margin = New Thickness(18, 5, 0, 0)
        }
        Signature.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")

        Dim Item As New StackPanel With {.Margin = New Thickness(0, 0, 0, 14)}
        Item.Children.Add(Body)
        Item.Children.Add(Signature)
        Return Item
    End Function

    '以下百宝箱功能暂未开放

    Public Shared Sub RubbishClear()
        Hint(Lang("Pages.PageOther.PageOtherTest_xaml.023"))
    End Sub
    Public Shared Sub MemoryOptimize(ShowHint As Boolean)
        If ShowHint Then Hint(Lang("Pages.PageOther.PageOtherTest_xaml.023"))
    End Sub
    Public Shared Sub MemoryOptimizeInternal(ShowHint As Boolean)
        If ShowHint Then Hint(Lang("Pages.PageOther.PageOtherTest_xaml.023"))
    End Sub
    Public Shared Function GetRandomCave() As String
        Return Lang("Pages.PageOther.PageOtherTest_xaml.024")
    End Function
    Public Shared Function GetRandomHint() As String
        Return Lang("Pages.PageOther.PageOtherTest_xaml.024")
    End Function
    Public Shared Function GetRandomPresetHint() As String
        Return Lang("Pages.PageOther.PageOtherTest_xaml.024")
    End Function

End Class

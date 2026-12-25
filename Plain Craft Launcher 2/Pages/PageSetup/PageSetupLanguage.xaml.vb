Public Class PageSetupLanguage

    Private IsUpdating As Boolean = False

    Private Sub PageSetupLanguage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        '重复加载部分
        PanBack.ScrollToHome()

        '非重复加载部分
        Static IsLoaded As Boolean = False
        If IsLoaded Then Return
        IsLoaded = True

        Reload()
    End Sub

    Public Sub Reload()
        FillLanguageCombo()
        FillPackList()
    End Sub

    Public Sub Reset()
        Try
            Settings.Reset("UiLanguage")
            Reload()
            Hint(Lang("Pages.PageSetup.PageSetupLanguage_xaml.001"), HintType.Green, False)
        Catch ex As Exception
            Logger.Error(ex, "初始化语言设置失败", LogBehavior.Alert)
        End Try
    End Sub

    ''' <summary>把可用语言填充到下拉框，并选中已保存的语言。</summary>
    Private Sub FillLanguageCombo()
        Dim Saved As String = Settings.Get(Of String)("UiLanguage")
        If String.IsNullOrWhiteSpace(Saved) Then Saved = "auto"
        IsUpdating = True
        Try
            ComboLanguage.Items.Clear()
            ComboLanguage.Items.Add(New MyComboBoxItem With {.Content = Lang("Pages.PageSetup.PageSetupLanguage_xaml.003"), .Tag = "auto"})
            For Each Def As ModLanguage.LanguageItem In ModLanguage.Definitions
                Dim Content As String = Def.Name
                If Not Def.IsBuiltIn Then Content = Content & Lang("Modules.ModSecret.027") & Def.SourceName & "）"
                ComboLanguage.Items.Add(New MyComboBoxItem With {.Content = Content, .Tag = Def.Code})
            Next
            Dim Target As MyComboBoxItem = Nothing
            For Each Item As MyComboBoxItem In ComboLanguage.Items
                If Item.Tag?.ToString() = Saved Then Target = Item
            Next
            If Target Is Nothing AndAlso ComboLanguage.Items.Count > 0 Then Target = TryCast(ComboLanguage.Items(0), MyComboBoxItem)
            ComboLanguage.SelectedItem = Target
        Finally
            IsUpdating = False
        End Try
        RefreshRegion()
    End Sub

    ''' <summary>刷新当前选中语言适用地区的提示。</summary>
    Private Sub RefreshRegion()
        Dim Code As String = GetSelectedCode()
        Dim Def As ModLanguage.LanguageItem = ModLanguage.GetDefinition(Code)
        If Def Is Nothing Then
            LabLanguageRegion.Text = ""
        Else
            LabLanguageRegion.Text = Lang("Pages.PageSetup.PageSetupLanguage_xaml.004").Replace("{Def.Region}", Def.Region)
        End If
    End Sub

    Private Function GetSelectedCode() As String
        Dim Item As MyComboBoxItem = TryCast(ComboLanguage.SelectedItem, MyComboBoxItem)
        If Item Is Nothing Then Return "auto"
        Return If(Item.Tag?.ToString(), "auto")
    End Function

    Private Sub ComboLanguage_SelectionChanged(sender As Object, e As SelectionChangedEventArgs) Handles ComboLanguage.SelectionChanged
        If IsUpdating Then Return
        Dim Code As String = GetSelectedCode()
        Dim OldCode As String = ModLanguage.CurrentCode
        Settings.Set("UiLanguage", Code)
        RefreshRegion()
        '目标语言（自动 = 系统语言）与当前语言不同时，提示重启以应用
        Dim Target As String = If(Code = "auto", ModLanguage.DetectSystemCode(), Code)
        If Target = OldCode Then Return
        If MyMsgBox(Lang("Pages.PageSetup.PageSetupLanguage_xaml.020"), Lang("FormMain_xaml.028"),
                    Lang("Pages.PageSetup.PageSetupLanguage_xaml.021"), Lang("FormMain_xaml.045")) = 1 Then
            StartProcess(PathExe)
            FormMain.EndProgramForce()
        End If
    End Sub

#Region "语言包顺序"

    ''' <summary>把语言包按优先级（从高到低）填充到列表。</summary>
    Private Sub FillPackList()
        PanPackList.Children.Clear()
        Dim Order As List(Of String) = ModLanguage.GetPackOrder()
        If Order Is Nothing OrElse Order.Count = 0 Then
            PanPackList.Children.Add(New TextBlock With {
                .Text = Lang("Pages.PageSetup.PageSetupLanguage_xaml.005"),
                .Opacity = 0.55, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(0, 0, 0, 6)})
            Return
        End If
        For i As Integer = 0 To Order.Count - 1
            PanPackList.Children.Add(BuildPackRow(Order(i), i, Order.Count))
        Next
    End Sub

    ''' <summary>构建单个语言包条目：名称与信息 + 上移 / 下移按钮。</summary>
    Private Function BuildPackRow(FileName As String, Index As Integer, Total As Integer) As FrameworkElement
        Dim Grid As New Grid With {.Margin = New Thickness(0, 3, 0, 0)}
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        '左侧：包名与信息
        Dim Pack As ModLanguage.LanguagePack = ModLanguage.GetPack(FileName)
        Dim Info As String = ""
        If Pack IsNot Nothing Then
            If Pack.HasDefinition AndAlso Pack.LangFileCount > 0 Then
                Info = $"定义 {Pack.DefinitionCount} 种语言 · {Pack.LangFileCount} 个语言文件"
            ElseIf Pack.HasDefinition Then
                Info = $"定义 {Pack.DefinitionCount} 种语言 · 无语言文件（使用内置或其他语言包的文件）"
            ElseIf Pack.LangFileCount > 0 Then
                Info = $"{Pack.LangFileCount} 个语言文件 · 无定义文件"
            Else
                Info = Lang("Pages.PageSetup.PageSetupLanguage_xaml.009")
            End If
        End If
        Dim PanText As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
        Dim LabName As New TextBlock With {.Text = FileName, .FontSize = 14, .TextTrimming = TextTrimming.CharacterEllipsis}
        Dim LabInfo As New TextBlock With {.Text = Info, .FontSize = 12, .Opacity = 0.55, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(0, 1, 10, 0)}
        PanText.Children.Add(LabName)
        PanText.Children.Add(LabInfo)
        Grid.Children.Add(PanText)
        Grid.SetColumn(PanText, 0)

        '右侧：上移 / 下移
        Dim BtnUp As New MyButton With {.Text = Lang("Pages.PageSetup.PageSetupLanguage_xaml.010"), .Padding = New Thickness(12, 4, 12, 4), .Margin = New Thickness(0, 0, 8, 0), .VerticalAlignment = VerticalAlignment.Center, .IsEnabled = (Index > 0)}
        AddHandler BtnUp.Click, Sub(sender, e) MovePack(FileName, -1)
        Grid.Children.Add(BtnUp)
        Grid.SetColumn(BtnUp, 1)

        Dim BtnDown As New MyButton With {.Text = Lang("Pages.PageSetup.PageSetupLanguage_xaml.011"), .Padding = New Thickness(12, 4, 12, 4), .VerticalAlignment = VerticalAlignment.Center, .IsEnabled = (Index < Total - 1)}
        AddHandler BtnDown.Click, Sub(sender, e) MovePack(FileName, 1)
        Grid.Children.Add(BtnDown)
        Grid.SetColumn(BtnDown, 2)

        Return Grid
    End Function

    ''' <summary>上移（Delta = -1）或下移（Delta = 1）某个语言包并保存顺序。</summary>
    Private Sub MovePack(FileName As String, Delta As Integer)
        Try
            Dim Order As List(Of String) = ModLanguage.GetPackOrder()
            Dim Index As Integer = Order.IndexOf(FileName)
            If Index < 0 Then Return
            Dim NewIndex As Integer = Index + Delta
            If NewIndex < 0 OrElse NewIndex >= Order.Count Then Return
            Order(Index) = Order(NewIndex)
            Order(NewIndex) = FileName
            ModLanguage.SetPackOrder(Order)
            Reload()
            Hint(Lang("Pages.PageSetup.PageSetupLanguage_xaml.012"), HintType.Green, False)
        Catch ex As Exception
            Logger.Error(ex, "调整语言包顺序失败", LogBehavior.Alert)
            Hint(Lang("Pages.PageSetup.PageSetupLanguage_xaml.014") & ex.Message, HintType.Red)
        End Try
    End Sub

    ''' <summary>重新扫描语言文件夹并刷新页面。</summary>
    Private Sub BtnRefreshPacks_Click(sender As Object, e As RoutedEventArgs) Handles BtnRefreshPacks.Click
        Try
            Directory.CreateDirectory(ModLanguage.LanguageFolder)
            ModLanguage.Load()
            Reload()
            Hint(Lang("Pages.PageSetup.PageSetupLanguage_xaml.015"), HintType.Green, False)
        Catch ex As Exception
            Logger.Error(ex, "刷新语言包失败", LogBehavior.Alert)
            Hint(Lang("Pages.PageSetup.PageSetupLanguage_xaml.017") & ex.Message, HintType.Red)
        End Try
    End Sub

#End Region

    Private Sub BtnOpenLangFolder_Click(sender As Object, e As RoutedEventArgs) Handles BtnOpenLangFolder.Click
        Try
            Directory.CreateDirectory(ModLanguage.LanguageFolder)
            OpenExplorer(ModLanguage.LanguageFolder)
        Catch ex As Exception
            Logger.Error(ex, "打开语言文件夹失败")
            Hint(Lang("Pages.PageSetup.PageSetupLanguage_xaml.019") & ex.Message, HintType.Red)
        End Try
    End Sub

End Class

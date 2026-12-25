Imports System.Windows.Markup

''' <summary>
''' XAML 标记扩展：返回指定语言键在当前语言下的内容。
''' 用法：Text="{l:Lang FormMain_xaml.049}"（l 为指向 clr-namespace:PCL 的 xmlns 前缀）。
''' 在 XAML 加载时求值一次，语言切换需重启后生效。
''' </summary>
Public Class LangExtension
    Inherits MarkupExtension

    ''' <summary>语言键，如 FormMain_xaml.049。</summary>
    Public Property Key As String

    Public Sub New()
    End Sub

    Public Sub New(Key As String)
        Me.Key = Key
    End Sub

    Public Overrides Function ProvideValue(ServiceProvider As IServiceProvider) As Object
        Return ModLanguage.Lang(Key)
    End Function
End Class

Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media

Public Class Repro3442
    Inherits  UserControl

    Public Shared ReadOnly BackgroundColorProperty As DependencyProperty = DependencyProperty.Register("BackgroundColor", GetType(Color), GetType(Color), New PropertyMetadata(""))
    Public Shared ReadOnly ForegroundColorProperty As DependencyProperty = DependencyProperty.Register("ForegroundColor", GetType(Color), GetType(Color), New PropertyMetadata(""))
    Public Shared ReadOnly OldColorProperty As DependencyProperty = DependencyProperty.Register("OldColor", GetType(Color), GetType(Color), New PropertyMetadata(""))

    Private backgroundColor_ As Color
    Private foregroundColor_ As Color
    Private oldColor_ As Color

    Public Property BackgroundColor As Color
        Get
            Return GetValue(BackgroundColorProperty)
        End Get

        Set
            SetValue(BackgroundColorProperty, value)
        End Set
    End Property

    Public Property ForegroundColor As Color
        Get
            Return GetValue(ForegroundColorProperty)
        End Get

        Set
            SetValue(ForegroundColorProperty, value)
        End Set
    End Property

    Public Property OldColor As Color
        Get
            Return GETVALUE(OldColorProperty)
        End Get

        Set
            SETVALUE(OldColorProperty, value)
        End Set
    End Property

End Class

Namespace Tests.Diagnostics
    ' https://github.com/SonarSource/sonar-dotnet/issues/3442
' Also see "Add WPF support in unit tests when targeting .Net Core" https://github.com/SonarSource/sonar-dotnet/issues/4883
Public Class SampleFor3442
    Inherits System.Windows.Controls.Primitives.ButtonBase

    Public Shared ReadOnly IsSpinningProperty As DependencyProperty = DependencyProperty.Register("IsSpinning", GetType(Boolean), GetType(SampleFor3442))

    Public Property IsSpinning As Boolean
        Get
            Return CBool(GetValue(IsSpinningProperty))
        End Get
        Set(ByVal value As Boolean)
            SetValue(IsSpinningProperty, value)
        End Set
    End Property
End Class
End Namespace

Imports System.Globalization
Imports System.Linq
Imports System.Text
Imports System.Web

''' <summary>
''' Gráficos sencillos en HTML + CSS (sin librerías externas). Una sola serie por gráfico, en el
''' azul de la marca; cada barra lleva su valor escrito y un tooltip al pasar el ratón o enfocarla.
''' Todo el texto se codifica con HtmlEncode.
''' </summary>
Public NotInheritable Class ChartHtml

    ''' <summary>Ranking en barras horizontales (etiqueta, valor y barra proporcional).</summary>
    Public Shared Function HorizontalBars(bars As IList(Of ChartBar), ranked As Boolean, ariaLabel As String) As String
        Dim html As New StringBuilder()
        html.Append("<ol class=""hbar-list").Append(If(ranked, " is-ranked", "")).Append(""" aria-label=""").Append(Encode(ariaLabel)).Append(""">")
        Dim position = 0
        For Each bar In bars
            position += 1
            html.Append("<li class=""hbar").Append(If(bar.IsHighlighted, " is-highlighted", "")).Append(""" tabindex=""0"" data-tip=""").Append(Encode(bar.Tooltip)).Append(""">")
            If ranked Then html.Append("<span class=""hbar-rank"">").Append(position.ToString(CultureInfo.InvariantCulture)).Append("</span>")
            html.Append("<span class=""hbar-body"">")
            html.Append("<span class=""hbar-head"">")
            html.Append("<span class=""hbar-label"">").Append(Encode(bar.Label))
            If Not String.IsNullOrEmpty(bar.SubLabel) Then html.Append(" <em>").Append(Encode(bar.SubLabel)).Append("</em>")
            html.Append("</span>")
            html.Append("<span class=""hbar-value"">").Append(Encode(bar.ValueText))
            If Not String.IsNullOrEmpty(bar.Detail) Then html.Append("<em>").Append(Encode(bar.Detail)).Append("</em>")
            html.Append("</span>")
            html.Append("</span>")
            html.Append("<span class=""hbar-track"" aria-hidden=""true""><span class=""hbar-fill"" style=""width:").Append(bar.Percent.ToString(CultureInfo.InvariantCulture)).Append("%""></span></span>")
            html.Append("</span></li>")
        Next
        html.Append("</ol>")
        Return html.ToString()
    End Function

    ''' <summary>Columnas verticales (series temporales cortas o días de la semana).</summary>
    Public Shared Function Columns(bars As IList(Of ChartBar), ariaLabel As String) As String
        Dim html As New StringBuilder()
        html.Append("<div class=""col-chart").Append(If(bars.Count > 8, " is-dense", "")).Append(If(bars.Any(Function(b) b.IsHighlighted), " has-highlight", "")).Append(""" role=""list"" aria-label=""").Append(Encode(ariaLabel)).Append(""" style=""--cols:").Append(bars.Count.ToString(CultureInfo.InvariantCulture)).Append(""">")
        For Each bar In bars
            html.Append("<div class=""week-bar").Append(If(bar.IsHighlighted, " is-highlighted", "")).Append(""" role=""listitem"" tabindex=""0"" data-tip=""").Append(Encode(bar.Tooltip)).Append(""" aria-label=""").Append(Encode(bar.Tooltip)).Append(""">")
            html.Append("<span class=""week-bar-value"">").Append(bar.Value.ToString("N0", CultureInfo.GetCultureInfo("es-ES"))).Append("</span>")
            html.Append("<span class=""week-bar-track""><span class=""week-bar-fill"" style=""height:").Append(bar.Percent.ToString(CultureInfo.InvariantCulture)).Append("%""></span></span>")
            html.Append("<span class=""week-bar-label"">").Append(Encode(bar.Label)).Append("</span>")
            html.Append("</div>")
        Next
        html.Append("</div>")
        Return html.ToString()
    End Function

    Private Shared Function Encode(value As String) As String
        Return HttpUtility.HtmlAttributeEncode(If(value, ""))
    End Function

End Class

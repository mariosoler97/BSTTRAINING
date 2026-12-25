Imports System.Globalization
Imports System.Text

''' <summary>
''' Gráfica del peso de MA'S FOOD TRACKER (0.128): SVG hecho en el servidor, sin librerías. Una sola serie (línea de
''' 2 px y un punto por pesada), rejilla discreta, sin leyenda ni segundo eje; los colores salen de las variables
''' --ft-* (Content/food.css) y cada punto lleva su texto para el aviso al pasar o tocar (Scripts/food-weight.js).
''' </summary>
Public NotInheritable Class FoodWeightChart

    Private Sub New()
    End Sub

    Private Const Width As Double = 340
    Private Const Height As Double = 200
    Private Const PadLeft As Double = 36
    Private Const PadRight As Double = 10
    Private Const PadTop As Double = 12
    Private Const PadBottom As Double = 26

    Private Shared ReadOnly Inv As CultureInfo = CultureInfo.InvariantCulture
    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public Shared Function Render(points As IList(Of FoodWeight), fromDate As Date, toDate As Date) As String
        If points Is Nothing OrElse points.Count = 0 Then Return ""
        Dim minKg = points.Min(Function(p) p.WeightKg)
        Dim maxKg = points.Max(Function(p) p.WeightKg)
        Dim span = Math.Max(2D, maxKg - minKg)
        Dim stepKg = NiceStep(span / 4D)
        Dim low = Math.Floor((minKg - span * 0.15D) / stepKg) * stepKg
        Dim high = Math.Ceiling((maxKg + span * 0.15D) / stepKg) * stepKg
        If high <= low Then high = low + stepKg
        Dim days = Math.Max(1.0, (toDate - fromDate).TotalDays)

        Dim x = Function(d As Date) PadLeft + (d - fromDate).TotalDays / days * (Width - PadLeft - PadRight)
        Dim y = Function(kg As Decimal) PadTop + CDbl((high - kg) / (high - low)) * (Height - PadTop - PadBottom)

        Dim svg As New StringBuilder()
        svg.Append("<svg class=""ft-wchart"" viewBox=""0 0 ").Append(N(Width)).Append(" "c).Append(N(Height)).
            Append(""" role=""group"" aria-label=""").Append(HttpUtility.HtmlAttributeEncode(Summary(points))).Append(""">")

        ' Rejilla horizontal con los kilos a la izquierda.
        Dim value = low
        While value <= high + 0.0001D
            Dim gy = y(value)
            svg.Append("<line class=""ft-wchart-grid"" x1=""").Append(N(PadLeft)).Append(""" x2=""").Append(N(Width - PadRight)).
                Append(""" y1=""").Append(N(gy)).Append(""" y2=""").Append(N(gy)).Append("""/>")
            svg.Append("<text class=""ft-wchart-label"" x=""").Append(N(PadLeft - 6)).Append(""" y=""").Append(N(gy + 3.5)).
                Append(""" text-anchor=""end"">").Append(Kg(value, stepKg < 1D)).Append("</text>")
            value += stepKg
        End While

        ' Meses abajo (cada dos si son muchos).
        Dim monthStart = New Date(fromDate.Year, fromDate.Month, 1)
        If monthStart < fromDate Then monthStart = monthStart.AddMonths(1)
        Dim monthCount = CInt(Math.Round(days / 30.4))
        Dim every = If(monthCount > 7, 2, 1)
        Dim index = 0
        Dim month = monthStart
        While month <= toDate
            If index Mod every = 0 Then
                svg.Append("<text class=""ft-wchart-label"" x=""").Append(N(x(month))).Append(""" y=""").Append(N(Height - 8)).
                    Append(""" text-anchor=""middle"">").Append(month.ToString("MMM", Es).TrimEnd("."c)).Append("</text>")
            End If
            index += 1
            month = month.AddMonths(1)
        End While

        ' Línea y puntos.
        If points.Count > 1 Then
            svg.Append("<polyline class=""ft-wchart-line"" points=""")
            For Each p In points
                svg.Append(N(x(p.WeighDate))).Append(","c).Append(N(y(p.WeightKg))).Append(" "c)
            Next
            svg.Append("""/>")
        End If
        For Each p In points
            Dim label = p.WeighDate.ToString("d MMM", Es) & " · " & Kg(p.WeightKg, True) & " kg"
            svg.Append("<g class=""ft-wchart-pt"" tabindex=""0"" role=""img"" aria-label=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""" data-ft-wpoint=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""">").
                Append("<title>").Append(HttpUtility.HtmlEncode(label)).Append("</title>").
                Append("<circle class=""ft-wchart-hit"" cx=""").Append(N(x(p.WeighDate))).Append(""" cy=""").Append(N(y(p.WeightKg))).Append(""" r=""12""/>").
                Append("<circle class=""ft-wchart-dot"" cx=""").Append(N(x(p.WeighDate))).Append(""" cy=""").Append(N(y(p.WeightKg))).Append(""" r=""4""/>").
                Append("</g>")
        Next
        svg.Append("</svg>")
        Return svg.ToString()
    End Function

    Private Shared Function Summary(points As IList(Of FoodWeight)) As String
        Dim first = points.First()
        Dim last = points.Last()
        Return "Peso del " & first.WeighDate.ToString("d MMM", Es) & " (" & Kg(first.WeightKg, True) & " kg) al " &
               last.WeighDate.ToString("d MMM", Es) & " (" & Kg(last.WeightKg, True) & " kg), " & points.Count & " pesadas."
    End Function

    Private Shared Function NiceStep(raw As Decimal) As Decimal
        For Each candidate In {0.5D, 1D, 2D, 5D, 10D, 20D}
            If raw <= candidate Then Return candidate
        Next
        Return 50D
    End Function

    Private Shared Function Kg(value As Decimal, withDecimal As Boolean) As String
        Return value.ToString(If(withDecimal, "0.#", "0"), Es)
    End Function

    Private Shared Function N(value As Double) As String
        Return Math.Round(value, 1).ToString("0.#", Inv)
    End Function

End Class

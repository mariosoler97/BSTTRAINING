Imports System.Globalization
Imports System.Text
Imports System.Web

''' <summary>
''' HTML del detalle de un día de surf (Surf.aspx, 0.60.0): una tarjeta por sesión con la altura de ola,
''' el mar de fondo, la dirección del mar, el viento, el agua y la curva de mareas del día (SVG + HTML, sin
''' librerías). Todo el texto va codificado. Las flechas apuntan hacia donde van el mar y el viento
''' (vienen de la dirección indicada).
''' </summary>
Public NotInheritable Class SurfDayHtml

    Private Sub New()
    End Sub

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Private Shared Function Enc(text As String) As String
        Return HttpUtility.HtmlEncode(If(text, ""))
    End Function

    ' ------------------------------------------------------------------ Textos

    ''' <summary>Altura aproximada respecto al cuerpo (orientativa: es la altura del mar mar adentro).</summary>
    Public Shared Function WaveBodyLabel(meters As Double) As String
        If meters < 0.3 Then Return "Plano"
        If meters < 0.6 Then Return "Por la rodilla"
        If meters < 0.9 Then Return "Por la cintura"
        If meters < 1.2 Then Return "Por el pecho"
        If meters < 1.6 Then Return "Por la cabeza"
        If meters < 2.2 Then Return "Por encima de la cabeza"
        If meters < 3.0 Then Return "Doble de la cabeza"
        Return "Grande"
    End Function

    ''' <summary>Nivel 0-4 para el color de la altura de ola.</summary>
    Private Shared Function WaveLevel(meters As Double) As Integer
        If meters < 0.6 Then Return 0
        If meters < 1.2 Then Return 1
        If meters < 2.2 Then Return 2
        If meters < 3.0 Then Return 3
        Return 4
    End Function

    Public Shared Function WindLabel(kmh As Double) As String
        If kmh < 8 Then Return "Calma"
        If kmh < 20 Then Return "Flojo"
        If kmh < 30 Then Return "Moderado"
        If kmh < 40 Then Return "Fresco"
        Return "Fuerte"
    End Function

    Private Shared Function M(value As Double) As String
        Return value.ToString("0.0", Es)
    End Function

    Private Shared Function Direction(degrees As Integer) As String
        Return SurfConditionsService.CardinalOf(degrees) & " · " & degrees.ToString(Es) & "°"
    End Function

    ''' <summary>Flecha que apunta hacia donde va (viene de <paramref name="fromDegrees"/>).</summary>
    Private Shared Function Arrow(fromDegrees As Integer, label As String) As String
        Dim towards = (fromDegrees + 180) Mod 360
        Return "<span class=""surf-arrow"" role=""img"" aria-label=""" & HttpUtility.HtmlAttributeEncode(label) & """>" &
               "<svg viewBox=""0 0 24 24"" width=""26"" height=""26"" style=""transform:rotate(" & towards.ToString(CultureInfo.InvariantCulture) & "deg)"" aria-hidden=""true"">" &
               "<path d=""M12 3l6 15-6-3.5L6 18z"" fill=""currentColor""></path></svg></span>"
    End Function

    ' ------------------------------------------------------------------ Resumen de la lista

    ''' <summary>Chips cortos para la fila de la lista del mes (ola, mar, viento).</summary>
    Public Shared Function Chips(session As SurfSession) As String
        If Not session.HasConditions Then Return ""
        Dim c = session.Conditions
        Dim html As New StringBuilder("<span class=""surf-chips"">")
        ' Ola: icono, altura, periodo y flecha de dirección del mar (0.65.0).
        If c.WaveHeight.HasValue Then
            Dim seaDir = If(c.WaveDirection, c.SwellDirection)
            Dim label = "Olas " & M(c.WaveHeight.Value) & " m" &
                        If(c.WavePeriod.HasValue, ", periodo " & c.WavePeriod.Value.ToString("0", Es) & " s", "") &
                        If(seaDir.HasValue, ", del " & SurfConditionsService.CardinalOf(seaDir.Value), "")
            html.Append("<span class=""surf-chip is-wave"" title=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""" aria-label=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""">")
            html.Append(WaveIcon)
            html.Append("<span>").Append(Enc(M(c.WaveHeight.Value) & " m")).Append("</span>")
            If c.WavePeriod.HasValue Then html.Append("<span class=""surf-chip-soft"">").Append(Enc(c.WavePeriod.Value.ToString("0", Es) & " s")).Append("</span>")
            If seaDir.HasValue Then html.Append(MiniArrow(seaDir.Value))
            html.Append("</span>")
        End If
        ' Viento: icono, flecha de dirección, dirección en letras y velocidad.
        If c.WindSpeed.HasValue Then
            Dim label = "Viento " & c.WindSpeed.Value.ToString("0", Es) & " km/h" &
                        If(String.IsNullOrEmpty(c.WindDirectionText), "", " del " & c.WindDirectionText)
            html.Append("<span class=""surf-chip is-wind"" title=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""" aria-label=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""">")
            html.Append(WindIcon)
            If c.WindDirection.HasValue Then html.Append(MiniArrow(c.WindDirection.Value))
            If Not String.IsNullOrEmpty(c.WindDirectionText) Then html.Append("<strong>").Append(Enc(c.WindDirectionText)).Append("</strong>")
            html.Append("<span>").Append(Enc(c.WindSpeed.Value.ToString("0", Es) & " km/h")).Append("</span>")
            html.Append("</span>")
        End If
        Return html.Append("</span>").ToString()
    End Function

    Private Const WaveIcon As String =
        "<svg class=""surf-chip-icon"" viewBox=""0 0 24 24"" width=""15"" height=""15"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" aria-hidden=""true"">" &
        "<path d=""M2 16c2.5 0 2.5-2 5-2s2.5 2 5 2 2.5-2 5-2 2.5 2 5 2""></path><path d=""M7 12c0-3.5 2.5-6 6-6 2 0 3.5 1 4 2.5-1.5-.5-4 0-4 3""></path></svg>"

    Private Const WindIcon As String =
        "<svg class=""surf-chip-icon"" viewBox=""0 0 24 24"" width=""15"" height=""15"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" aria-hidden=""true"">" &
        "<path d=""M3 8h10a2.5 2.5 0 1 0-2.5-2.5""></path><path d=""M3 12h15a3 3 0 1 1-3 3""></path><path d=""M3 16h7""></path></svg>"

    ''' <summary>Flecha pequeña hacia donde va el mar o el viento (viene de <paramref name="fromDegrees"/>).</summary>
    Private Shared Function MiniArrow(fromDegrees As Integer) As String
        Dim towards = (fromDegrees + 180) Mod 360
        Return "<svg class=""surf-chip-arrow"" viewBox=""0 0 24 24"" width=""13"" height=""13"" style=""transform:rotate(" &
               towards.ToString(CultureInfo.InvariantCulture) & "deg)"" aria-hidden=""true""><path d=""M12 3l6 15-6-3.5L6 18z"" fill=""currentColor""></path></svg>"
    End Function

    ' ------------------------------------------------------------------ Tarjeta de sesión

    Public Shared Function SessionCard(session As SurfSession) As String
        Dim html As New StringBuilder()
        Dim spot = SurfSpots.Find(session.SpotKey)
        html.Append("<article class=""surf-card"">")

        ' Cabecera: spot y datos de la sesión.
        html.Append("<header class=""surf-card-head""><div>")
        html.Append("<h3>").Append(Enc(If(String.IsNullOrWhiteSpace(session.Spot), "Surf", session.Spot))).Append("</h3>")
        If spot IsNot Nothing Then html.Append("<p class=""surf-card-place"">").Append(Enc(spot.Group)).Append("</p>")
        html.Append("</div><div class=""surf-card-meta"">")
        html.Append("<span>").Append(Enc(session.DurationText)).Append("</span>")
        html.Append("<span class=""kcal-text"">").Append(Enc(session.CaloriesText)).Append("</span>")
        html.Append("</div></header>")

        If session.HasConditions Then
            AppendConditions(html, session.Conditions)
        ElseIf session.SpotLatitude.HasValue Then
            html.Append("<p class=""surf-card-empty"">Todavía no tenemos las condiciones de este día; se completarán solas en tu próxima visita.</p>")
        Else
            html.Append("<p class=""surf-card-empty"">Sin condiciones: el sitio no se marcó en el mapa.</p>")
        End If

        If session.HasNotes Then html.Append("<p class=""history-note surf-card-note"">«").Append(Enc(session.Notes)).Append("»</p>")

        html.Append("<footer class=""surf-card-foot"">")
        html.Append("<button type=""button"" class=""btn btn-ghost btn-sm"" data-surf-delete=""").Append(session.SurfSessionId.ToString(CultureInfo.InvariantCulture)).Append(""">Borrar sesión</button>")
        html.Append("</footer></article>")
        Return html.ToString()
    End Function

    Private Shared Sub AppendConditions(html As StringBuilder, c As SurfConditions)
        ' Altura de ola (lo principal).
        If c.WaveHeight.HasValue Then
            Dim low = c.WaveHeight.Value
            Dim high = If(c.WaveHeightMax, low)
            html.Append("<section class=""surf-hero is-level-").Append(WaveLevel(high).ToString(CultureInfo.InvariantCulture)).Append(""">")
            html.Append("<span class=""surf-hero-label"">Olas</span>")
            html.Append("<p class=""surf-hero-value""><strong>").Append(Enc(If(high - low >= 0.1, M(low) & "–" & M(high), M(low)))).Append("</strong><span>m</span></p>")
            html.Append("<p class=""surf-hero-body"">").Append(Enc(WaveBodyLabel(high))).Append(" <span>(aprox.)</span></p>")
            Dim bar = Math.Min(100, Math.Max(6, high / 3.5 * 100))
            html.Append("<span class=""surf-hero-bar""><span style=""width:").Append(bar.ToString("0", CultureInfo.InvariantCulture)).Append("%""></span></span>")
            html.Append("</section>")
        End If

        html.Append("<div class=""surf-tiles"">")
        ' Mar de fondo.
        If c.SwellHeight.HasValue OrElse c.SwellPeriod.HasValue Then
            html.Append("<section class=""surf-tile""><span class=""surf-tile-label"">Mar de fondo</span><div class=""surf-tile-main"">")
            If c.SwellDirection.HasValue Then html.Append(Arrow(c.SwellDirection.Value, "Mar de fondo del " & SurfConditionsService.CardinalOf(c.SwellDirection.Value)))
            html.Append("<p class=""surf-tile-value"">")
            If c.SwellHeight.HasValue Then html.Append(Enc(M(c.SwellHeight.Value))).Append("<small>m</small>")
            If c.SwellPeriod.HasValue Then html.Append(" <span class=""surf-tile-sep"">·</span> ").Append(Enc(c.SwellPeriod.Value.ToString("0", Es))).Append("<small>s</small>")
            html.Append("</p></div>")
            If c.SwellDirection.HasValue Then html.Append("<p class=""surf-tile-sub"">Del ").Append(Enc(Direction(c.SwellDirection.Value))).Append("</p>")
            html.Append("</section>")
        End If
        ' Dirección del mar (oleaje total) y periodo.
        If c.WaveDirection.HasValue OrElse c.WavePeriod.HasValue Then
            html.Append("<section class=""surf-tile""><span class=""surf-tile-label"">Dirección del mar</span><div class=""surf-tile-main"">")
            If c.WaveDirection.HasValue Then
                html.Append(Arrow(c.WaveDirection.Value, "Mar del " & SurfConditionsService.CardinalOf(c.WaveDirection.Value)))
                html.Append("<p class=""surf-tile-value"">").Append(Enc(SurfConditionsService.CardinalOf(c.WaveDirection.Value))).Append("<small>").Append(Enc(c.WaveDirection.Value.ToString(Es) & "°")).Append("</small></p>")
            End If
            html.Append("</div>")
            If c.WavePeriod.HasValue Then html.Append("<p class=""surf-tile-sub"">Periodo ").Append(Enc(c.WavePeriod.Value.ToString("0.0", Es))).Append(" s</p>")
            html.Append("</section>")
        End If
        ' Viento.
        If c.WindSpeed.HasValue Then
            html.Append("<section class=""surf-tile""><span class=""surf-tile-label"">Viento · ").Append(Enc(WindLabel(c.WindSpeed.Value))).Append("</span><div class=""surf-tile-main"">")
            If c.WindDirection.HasValue Then html.Append(Arrow(c.WindDirection.Value, "Viento del " & SurfConditionsService.CardinalOf(c.WindDirection.Value)))
            html.Append("<p class=""surf-tile-value"">").Append(Enc(c.WindSpeed.Value.ToString("0", Es))).Append("<small>km/h</small></p></div>")
            html.Append("<p class=""surf-tile-sub"">")
            If c.WindDirection.HasValue Then html.Append("Del ").Append(Enc(Direction(c.WindDirection.Value)))
            If c.WindGusts.HasValue Then html.Append(If(c.WindDirection.HasValue, " · ", "")).Append("Rachas ").Append(Enc(c.WindGusts.Value.ToString("0", Es))).Append(" km/h")
            html.Append("</p></section>")
        End If
        ' Agua.
        If c.WaterTemperature.HasValue Then
            html.Append("<section class=""surf-tile""><span class=""surf-tile-label"">Agua</span><div class=""surf-tile-main"">")
            html.Append("<span class=""surf-tile-icon"" aria-hidden=""true""><svg viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round""><path d=""M14 14.8V4a2 2 0 1 0-4 0v10.8a4 4 0 1 0 4 0z""></path></svg></span>")
            html.Append("<p class=""surf-tile-value"">").Append(Enc(c.WaterTemperature.Value.ToString("0.0", Es))).Append("<small>°C</small></p></div>")
            html.Append("<p class=""surf-tile-sub"">").Append(Enc(WetsuitHint(c.WaterTemperature.Value))).Append("</p></section>")
        End If
        html.Append("</div>")

        If c.Tides.Count > 0 Then AppendTides(html, c.Tides)
        html.Append("<p class=""surf-card-source"">Resumen de 7 a 20 h · <a href=""https://open-meteo.com/"" target=""_blank"" rel=""noopener"">Open-Meteo</a> (CC BY 4.0)</p>")
    End Sub

    Private Shared Function WetsuitHint(celsius As Double) As String
        If celsius < 12 Then Return "Traje 5/4 o más, escarpines"
        If celsius < 15 Then Return "Traje 4/3"
        If celsius < 18 Then Return "Traje 3/2"
        If celsius < 22 Then Return "Traje corto o 2 mm"
        Return "Licra o bañador"
    End Function

    ' ------------------------------------------------------------------ Mareas

    ''' <summary>
    ''' Curva del día (0-24 h) a partir de pleamares y bajamares (interpolación coseno entre extremos; antes
    ''' del primero y después del último se supone un extremo contrario a ~6 h 12 min).
    ''' </summary>
    Private Shared Sub AppendTides(html As StringBuilder, tides As List(Of SurfTide))
        Dim inv = CultureInfo.InvariantCulture
        Dim sorted = tides.OrderBy(Function(t) t.TideTime).ToList()
        Dim day = sorted(0).TideTime.Date
        Const HalfPeriod As Double = 6.21
        Dim points As New List(Of Tuple(Of Double, Double))
        For Each t In sorted
            points.Add(Tuple.Create((t.TideTime - day).TotalHours, t.HeightMeters))
        Next
        Dim firstOpposite = If(sorted.Count > 1, sorted(1).HeightMeters, -sorted(0).HeightMeters)
        Dim lastOpposite = If(sorted.Count > 1, sorted(sorted.Count - 2).HeightMeters, -sorted(0).HeightMeters)
        points.Insert(0, Tuple.Create(points(0).Item1 - HalfPeriod, firstOpposite))
        points.Add(Tuple.Create(points(points.Count - 1).Item1 + HalfPeriod, lastOpposite))

        Dim samples As New List(Of Tuple(Of Double, Double))
        For step15 = 0 To 96
            Dim hour = step15 / 4.0
            Dim segment = 0
            While segment < points.Count - 2 AndAlso points(segment + 1).Item1 < hour
                segment += 1
            End While
            Dim a = points(segment), b = points(segment + 1)
            Dim span = Math.Max(0.01, b.Item1 - a.Item1)
            Dim f = Math.Max(0, Math.Min(1, (hour - a.Item1) / span))
            Dim level = (a.Item2 + b.Item2) / 2 + (a.Item2 - b.Item2) / 2 * Math.Cos(Math.PI * f)
            samples.Add(Tuple.Create(hour, level))
        Next
        Dim minLevel = samples.Min(Function(s) s.Item2)
        Dim maxLevel = samples.Max(Function(s) s.Item2)
        Dim range = Math.Max(0.2, maxLevel - minLevel)
        ' Coordenadas: x 0-240 (10 por hora), y 8-92 (alto = arriba).
        Dim toY = Function(level As Double) 92 - (level - minLevel) / range * 84
        Dim line As New StringBuilder()
        For i = 0 To samples.Count - 1
            line.Append(If(i = 0, "M", "L")).Append((samples(i).Item1 * 10).ToString("0.##", inv)).Append(" ").Append(toY(samples(i).Item2).ToString("0.##", inv)).Append(" ")
        Next
        Dim area = line.ToString() & "L240 100 L0 100 Z"

        html.Append("<section class=""surf-tide""><span class=""surf-tile-label"">Mareas del día <span class=""surf-tide-note"">(aproximadas)</span></span>")
        html.Append("<div class=""surf-tide-chart"">")
        html.Append("<svg viewBox=""0 0 240 100"" preserveAspectRatio=""none"" aria-hidden=""true"">")
        html.Append("<rect class=""surf-tide-day"" x=""70"" y=""0"" width=""130"" height=""100""></rect>")
        For h = 6 To 18 Step 6
            html.Append("<line class=""surf-tide-grid"" x1=""").Append((h * 10).ToString(inv)).Append(""" y1=""0"" x2=""").Append((h * 10).ToString(inv)).Append(""" y2=""100""></line>")
        Next
        html.Append("<path class=""surf-tide-area"" d=""").Append(area).Append("""></path>")
        html.Append("<path class=""surf-tide-line"" d=""").Append(line.ToString().Trim()).Append("""></path>")
        html.Append("</svg>")
        For Each t In sorted
            Dim x = (t.TideTime - day).TotalHours / 24 * 100
            Dim y = toY(t.HeightMeters)
            html.Append("<span class=""surf-tide-point ").Append(If(t.IsHigh, "is-high", "is-low")).Append(""" style=""left:").Append(x.ToString("0.##", inv)).Append("%;top:").Append(y.ToString("0.##", inv)).Append("%"">")
            html.Append("<span class=""surf-tide-tag"">").Append(Enc(t.TideTime.ToString("HH:mm", Es))).Append("</span></span>")
        Next
        html.Append("</div>")
        html.Append("<div class=""surf-tide-axis"" aria-hidden=""true""><span>0 h</span><span>6 h</span><span>12 h</span><span>18 h</span><span>24 h</span></div>")
        html.Append("<ul class=""surf-tide-list"">")
        For Each t In sorted
            html.Append("<li class=""").Append(If(t.IsHigh, "is-high", "is-low")).Append(""">")
            html.Append("<span class=""surf-tide-kind"">").Append(If(t.IsHigh, "Pleamar", "Bajamar")).Append("</span>")
            html.Append("<strong>").Append(Enc(t.TideTime.ToString("HH:mm", Es))).Append("</strong>")
            html.Append("<span>").Append(Enc(t.HeightMeters.ToString("+0.0;-0.0;0.0", Es) & " m")).Append("</span></li>")
        Next
        html.Append("</ul></section>")
    End Sub

End Class

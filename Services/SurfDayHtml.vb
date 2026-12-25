Imports System.Globalization
Imports System.Text
Imports System.Web

''' <summary>
''' HTML del detalle de un día de surf (Surf.aspx, 0.60.0): una tarjeta por sesión con la altura de ola,
''' el mar de fondo, la dirección del mar, el viento y el agua (HTML, sin librerías; sin mareas ni
''' descripciones como «por la cabeza» desde la 0.77.0). Todo el texto va codificado. Las flechas apuntan hacia donde van el mar y el viento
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

    ''' <summary>Nivel 0-4 para el color de la altura de ola.</summary>
    Private Shared Function WaveLevel(meters As Double) As Integer
        If meters < 0.6 Then Return 0
        If meters < 1.2 Then Return 1
        If meters < 2.2 Then Return 2
        If meters < 3.0 Then Return 3
        Return 4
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
        If Not session.HasConditions AndAlso Not session.WaveEnergy.HasValue Then Return ""
        Dim c = If(session.Conditions, New SurfConditions())
        Dim html As New StringBuilder("<span class=""surf-chips"">")
        ' Ola: icono, altura, periodo y flecha de dirección del mar (0.65.0).
        If Not c.WaveHeight.HasValue AndAlso session.WaveEnergy.HasValue Then
            html.Append("<span class=""surf-chip"">").Append(EnergyIcon).Append("<span>").Append(Enc(session.WaveEnergyText)).Append("</span></span>")
        End If
        If c.WaveHeight.HasValue Then
            Dim seaDir = If(c.WaveDirection, c.SwellDirection)
            Dim label = "Olas " & M(c.WaveHeight.Value) & " m" &
                        If(c.WavePeriod.HasValue, ", periodo " & c.WavePeriod.Value.ToString("0", Es) & " s", "") &
                        ", energía " & If(session.WaveEnergy.HasValue, session.WaveEnergyText, "no disponible") &
                        If(seaDir.HasValue, ", del " & SurfConditionsService.CardinalOf(seaDir.Value), "")
            html.Append("<span class=""surf-chip is-wave"" title=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""" aria-label=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append(""">")
            html.Append(WaveIcon)
            html.Append("<strong>").Append(Enc(M(c.WaveHeight.Value) & " m")).Append("</strong>")
            If c.WavePeriod.HasValue Then html.Append("<span class=""surf-chip-soft"">").Append(Enc(c.WavePeriod.Value.ToString("0", Es) & " s")).Append("</span>")
            html.Append("<span class=""surf-chip-soft surf-chip-energy"">").Append(EnergyIcon).Append(EnergyValue(session)).Append("</span>")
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

    ''' <summary>Periodo: reloj.</summary>
    Private Const PeriodIcon As String =
        "<svg class=""surf-chip-icon"" viewBox=""0 0 24 24"" width=""15"" height=""15"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true"">" &
        "<circle cx=""12"" cy=""12"" r=""9""></circle><path d=""M12 7v5l3.5 2""></path></svg>"

    Private Const EnergyIcon As String =
        "<svg class=""surf-chip-icon"" viewBox=""0 0 24 24"" width=""15"" height=""15"" fill=""currentColor"" aria-hidden=""true"">" &
        "<path d=""M13.5 2 5 13.5h5.5L9.5 22 19 10h-6z""></path></svg>"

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

        AppendHero(html, session)
        If session.HasConditions Then
            AppendConditions(html, session)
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

    ''' <summary>Lo principal: el tamaño en grande y, debajo, en pequeño, el periodo y la energía (0.170).</summary>
    Private Shared Sub AppendHero(html As StringBuilder, session As SurfSession)
        Dim c = If(session.HasConditions, session.Conditions, New SurfConditions())
        If Not c.WaveHeight.HasValue AndAlso Not c.WavePeriod.HasValue AndAlso Not session.WaveEnergy.HasValue Then Return
        Dim low = c.WaveHeight.GetValueOrDefault()
        Dim high = If(c.WaveHeightMax, low)
        html.Append("<section class=""surf-hero is-level-").Append(WaveLevel(high).ToString(CultureInfo.InvariantCulture)).Append(""">")
        html.Append("<span class=""surf-hero-label"">Olas</span>")
        If c.WaveHeight.HasValue Then
            html.Append("<p class=""surf-hero-value""><strong>").Append(Enc(If(high - low >= 0.1, M(low) & "–" & M(high), M(low)))).Append("</strong><span>m</span></p>")
        End If
        html.Append("<dl class=""surf-hero-extra"">")
        If c.WavePeriod.HasValue Then html.Append("<div title=""Periodo""><dt>" & PeriodIcon & "<span class=""visually-hidden"">Periodo</span></dt><dd>").Append(Enc(c.WavePeriod.Value.ToString("0", Es))).Append(" s</dd></div>")
        html.Append("<div title=""Energía de las olas""><dt>" & EnergyIcon & "<span class=""visually-hidden"">Energía</span></dt><dd>").Append(EnergyValue(session)).Append("</dd></div>")
        html.Append("</dl>")
        html.Append("</section>")
        ' Sin condiciones no sale el pie de Open-Meteo: la fuente de la energía va aquí.
        If Not session.HasConditions Then html.Append("<p class=""surf-card-source"">").Append(EnergySource(session)).Append("</p>")
    End Sub

    ''' <summary>Energía, o «N/A» si no se pudo copiar de Surf-Forecast (HTML).</summary>
    Private Shared Function EnergyValue(session As SurfSession) As String
        Return If(session.WaveEnergy.HasValue, Enc(session.WaveEnergyText), "<span title=""No disponible"">N/A</span>")
    End Function

    ''' <summary>De dónde sale la energía (HTML); vacío si no viene de Surf-Forecast.</summary>
    Private Shared Function EnergySource(session As SurfSession) As String
        Dim slot = SurfEnergyService.SlotText(session.WaveEnergySource)
        If Not session.WaveEnergy.HasValue OrElse slot.Length = 0 Then Return ""
        Return "Energía prevista " & Enc(slot) & " · <a href=""" & HttpUtility.HtmlAttributeEncode(If(SurfEnergyService.PageUrl(session.SpotKey), "https://www.surf-forecast.com/")) & """ target=""_blank"" rel=""noopener"">Surf-Forecast</a>"
    End Function

    Private Shared Sub AppendConditions(html As StringBuilder, session As SurfSession)
        Dim c = session.Conditions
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
        ' Dirección del mar (oleaje total); su periodo va con el tamaño.
        If c.WaveDirection.HasValue Then
            html.Append("<section class=""surf-tile""><span class=""surf-tile-label"">Dirección del mar</span><div class=""surf-tile-main"">")
            html.Append(Arrow(c.WaveDirection.Value, "Mar del " & SurfConditionsService.CardinalOf(c.WaveDirection.Value)))
            html.Append("<p class=""surf-tile-value"">").Append(Enc(SurfConditionsService.CardinalOf(c.WaveDirection.Value))).Append("<small>").Append(Enc(c.WaveDirection.Value.ToString(Es) & "°")).Append("</small></p>")
            html.Append("</div></section>")
        End If
        ' Viento.
        If c.WindSpeed.HasValue Then
            html.Append("<section class=""surf-tile""><span class=""surf-tile-label"">Viento</span><div class=""surf-tile-main"">")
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
            html.Append("</section>")
        End If
        html.Append("</div>")

        html.Append("<p class=""surf-card-source"">Resumen de 7 a 20 h · <a href=""https://open-meteo.com/"" target=""_blank"" rel=""noopener"">Open-Meteo</a> (CC BY 4.0)")
        Dim source = EnergySource(session)
        If source.Length > 0 Then html.Append("<br>").Append(source)
        html.Append("</p>")
    End Sub

End Class

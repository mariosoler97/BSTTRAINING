Imports System.Globalization

''' <summary>Utilidades de fechas y formatos usados en toda la aplicación.</summary>
Public Module AppDates

    Private ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")
    Private ReadOnly DayNames As String() = {"Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado"}
    Private ReadOnly DayShortNames As String() = {"DOM", "LUN", "MAR", "MIÉ", "JUE", "VIE", "SÁB"}

    Public Function GetMondayOfWeek(value As Date) As Date
        Dim offset As Integer = (CInt(value.DayOfWeek) + 6) Mod 7
        Return value.Date.AddDays(-offset)
    End Function

    Public Function GetNextWeekStart() As Date
        Return GetMondayOfWeek(Date.Today).AddDays(7)
    End Function

    Public Function TryParseIsoDate(value As String, ByRef result As Date) As Boolean
        Return Date.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, result)
    End Function

    Public Function TryParseWeek(value As String) As Date?
        If String.IsNullOrWhiteSpace(value) Then Return Nothing
        Dim parsed As Date
        If TryParseIsoDate(value.Trim(), parsed) Then Return GetMondayOfWeek(parsed)
        If Date.TryParse(value, Es, DateTimeStyles.None, parsed) Then Return GetMondayOfWeek(parsed)
        Return Nothing
    End Function

    Public Function WeekStartParam(value As Date) As String
        Return GetMondayOfWeek(value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function

    Public Function FormatWeekRange(start As Date) As String
        Dim s = GetMondayOfWeek(start)
        Dim e = s.AddDays(6)
        If s.Month = e.Month Then
            Return s.Day.ToString(CultureInfo.InvariantCulture) & " – " & e.Day.ToString(CultureInfo.InvariantCulture) & " de " & Es.DateTimeFormat.GetMonthName(s.Month)
        End If
        Return s.Day.ToString(CultureInfo.InvariantCulture) & " " & ShortMonth(s.Month) & " – " & e.Day.ToString(CultureInfo.InvariantCulture) & " " & ShortMonth(e.Month)
    End Function

    Public Function FormatLongDate(value As Date) As String
        Return DayNames(CInt(value.DayOfWeek)) & ", " & value.Day.ToString(CultureInfo.InvariantCulture) & " de " & Es.DateTimeFormat.GetMonthName(value.Month)
    End Function

    Public Function FormatShortDate(value As Date) As String
        Return value.Day.ToString(CultureInfo.InvariantCulture) & " " & ShortMonth(value.Month)
    End Function

    Public Function DayName(value As Date) As String
        Return DayNames(CInt(value.DayOfWeek))
    End Function

    Public Function DayShort(value As Date) As String
        Return DayShortNames(CInt(value.DayOfWeek))
    End Function

    Public Function MonthName(month As Integer) As String
        Dim name = Es.DateTimeFormat.GetMonthName(month)
        If String.IsNullOrEmpty(name) Then Return name
        Return Char.ToUpper(name(0), Es) & name.Substring(1)
    End Function

    Public Function ShortMonth(month As Integer) As String
        Return Es.DateTimeFormat.GetAbbreviatedMonthName(month).TrimEnd("."c)
    End Function

    Public Function FormatDuration(seconds As Integer) As String
        If seconds <= 0 Then Return "0 min"
        If seconds < 60 Then Return seconds.ToString(CultureInfo.InvariantCulture) & " s"
        Dim totalMinutes = CInt(Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero))
        If totalMinutes < 60 Then Return totalMinutes.ToString(CultureInfo.InvariantCulture) & " min"
        Dim hours = totalMinutes \ 60
        Dim minutes = totalMinutes Mod 60
        If minutes = 0 Then Return hours.ToString(CultureInfo.InvariantCulture) & " h"
        Return hours.ToString(CultureInfo.InvariantCulture) & " h " & minutes.ToString(CultureInfo.InvariantCulture) & " min"
    End Function

    Public Function FormatSeconds(value As Integer) As String
        If value <= 0 Then Return "—"
        If value < 60 Then Return value.ToString(CultureInfo.InvariantCulture) & " s"
        Dim minutes = value \ 60
        Dim rest = value Mod 60
        If rest = 0 Then Return minutes.ToString(CultureInfo.InvariantCulture) & " min"
        Return minutes.ToString(CultureInfo.InvariantCulture) & ":" & rest.ToString("00", CultureInfo.InvariantCulture) & " min"
    End Function

    Public Function StartOfMonth(value As Date) As Date
        Return New Date(value.Year, value.Month, 1)
    End Function

    Public Function EndOfMonth(value As Date) As Date
        Return New Date(value.Year, value.Month, Date.DaysInMonth(value.Year, value.Month))
    End Function

End Module

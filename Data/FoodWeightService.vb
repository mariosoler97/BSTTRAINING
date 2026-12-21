Imports System.Globalization

''' <summary>Una pesada (0.128).</summary>
Public Class FoodWeight
    Public Property WeighDate As Date
    Public Property WeightKg As Decimal
End Class

''' <summary>Resumen de un mes para comparar las kcal con el peso (0.128).</summary>
Public Class FoodWeightMonth
    Public Property Month As Date
    ''' <summary>Última pesada del mes; Nothing si no hubo.</summary>
    Public Property LastKg As Decimal?
    ''' <summary>Cambio frente a la última pesada anterior a este mes; Nothing si falta alguna.</summary>
    Public Property ChangeKg As Decimal?
    Public Property LoggedDays As Integer
    Public Property AverageKcal As Integer
    ''' <summary>Media de (comido − lo que te tocaba) en los días apuntados: negativo = déficit.</summary>
    Public Property AverageBalance As Integer
End Class

''' <summary>
''' Peso de MA'S FOOD TRACKER (0.128, tabla FoodWeights): una pesada por usuario y día. Todo filtra por UserId.
''' La pesada más reciente se copia también al peso del perfil (Users.WeightKg), que usan la propuesta de
''' objetivo (FoodGoalCalculator) y las calorías de BST Training (CalorieEstimator).
''' </summary>
Public NotInheritable Class FoodWeightService

    Private Sub New()
    End Sub

    Public Const MinKg As Decimal = 30D
    Public Const MaxKg As Decimal = 300D

    ''' <summary>Guarda (o cambia) la pesada de ese día. Devuelve el error o "".</summary>
    Public Shared Function Save(userId As Integer, day As Date, kg As Decimal) As String
        day = day.Date
        If day > Date.Today Then Return "No puedes apuntar el peso de un día que aún no ha llegado."
        If Not FoodService.IsAllowedDate(day) Then Return "Solo se puede apuntar el peso de los dos últimos años."
        If kg < MinKg OrElse kg > MaxKg Then Return "El peso tiene que estar entre 30 y 300 kg."
        kg = Math.Round(kg, 1)
        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Using command = connection.CreateCommand()
                    command.Transaction = transaction
                    command.CommandText =
                        "UPDATE dbo.FoodWeights WITH (UPDLOCK, SERIALIZABLE) SET WeightKg = @Kg WHERE UserId = @UserId AND WeighDate = @Day; " &
                        "IF @@ROWCOUNT = 0 INSERT INTO dbo.FoodWeights (UserId, WeighDate, WeightKg) VALUES (@UserId, @Day, @Kg); " &
                        "IF NOT EXISTS (SELECT 1 FROM dbo.FoodWeights WHERE UserId = @UserId AND WeighDate > @Day) " &
                        "  UPDATE dbo.Users SET WeightKg = @Kg WHERE UserId = @UserId;"
                    command.Parameters.Add(Db.Param("@UserId", userId))
                    command.Parameters.Add(New SqlClient.SqlParameter("@Day", SqlDbType.Date) With {.Value = day})
                    command.Parameters.Add(New SqlClient.SqlParameter("@Kg", SqlDbType.Decimal) With {.Precision = 5, .Scale = 1, .Value = kg})
                    command.ExecuteNonQuery()
                End Using
                transaction.Commit()
            End Using
        End Using
        Return ""
    End Function

    ''' <summary>Borra la pesada de ese día. El peso del perfil no cambia.</summary>
    Public Shared Function Delete(userId As Integer, day As Date) As Boolean
        Return Db.Execute("DELETE FROM dbo.FoodWeights WHERE UserId = @UserId AND WeighDate = @Day",
                          Db.Param("@UserId", userId), New SqlClient.SqlParameter("@Day", SqlDbType.Date) With {.Value = day.Date}) > 0
    End Function

    ''' <summary>Pesadas entre las dos fechas (incluidas), de la más antigua a la más reciente.</summary>
    Public Shared Function GetBetween(userId As Integer, fromDate As Date, toDate As Date) As List(Of FoodWeight)
        Dim table = Db.Query(
            "SELECT WeighDate, WeightKg FROM dbo.FoodWeights WHERE UserId = @UserId AND WeighDate >= @From AND WeighDate <= @To ORDER BY WeighDate",
            Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@From", SqlDbType.Date) With {.Value = fromDate.Date},
            New SqlClient.SqlParameter("@To", SqlDbType.Date) With {.Value = toDate.Date})
        Return (From row In table.AsEnumerable()
                Select New FoodWeight With {.WeighDate = Db.DateValue(row, "WeighDate").Date,
                                            .WeightKg = Convert.ToDecimal(row("WeightKg"), CultureInfo.InvariantCulture)}).ToList()
    End Function

    ''' <summary>Últimas pesadas (la más reciente primero).</summary>
    Public Shared Function GetRecent(userId As Integer, take As Integer) As List(Of FoodWeight)
        Dim table = Db.Query(
            "SELECT TOP (@Take) WeighDate, WeightKg FROM dbo.FoodWeights WHERE UserId = @UserId ORDER BY WeighDate DESC",
            Db.Param("@UserId", userId), Db.Param("@Take", take))
        Return (From row In table.AsEnumerable()
                Select New FoodWeight With {.WeighDate = Db.DateValue(row, "WeighDate").Date,
                                            .WeightKg = Convert.ToDecimal(row("WeightKg"), CultureInfo.InvariantCulture)}).ToList()
    End Function

    ''' <summary>
    ''' Mes a mes (el más reciente primero): última pesada, cambio frente a la anterior y kcal medias frente a lo
    ''' que tocaba comer (FoodCalendarCell.Budget, que ya suma el ejercicio si así lo tiene el objetivo).
    ''' </summary>
    Public Shared Function GetMonths(userId As Integer, goal As FoodGoal, months As Integer) As List(Of FoodWeightMonth)
        Dim firstMonth = New Date(Date.Today.Year, Date.Today.Month, 1).AddMonths(-(months - 1))
        Dim weights = GetBetween(userId, firstMonth.AddYears(-1), Date.Today)
        Dim days = FoodService.GetDays(userId, goal, firstMonth, Date.Today.AddDays(1))
        Dim result As New List(Of FoodWeightMonth)
        For i = 0 To months - 1
            Dim month = firstMonth.AddMonths(i)
            Dim nextMonth = month.AddMonths(1)
            Dim inMonth = weights.Where(Function(w) w.WeighDate >= month AndAlso w.WeighDate < nextMonth).ToList()
            Dim before = weights.Where(Function(w) w.WeighDate < month).LastOrDefault()
            Dim logged = days.Where(Function(d) d.HasEntries AndAlso d.CellDate >= month AndAlso d.CellDate < nextMonth).ToList()
            Dim item As New FoodWeightMonth With {.Month = month, .LoggedDays = logged.Count}
            If inMonth.Count > 0 Then
                item.LastKg = inMonth.Last().WeightKg
                Dim reference = If(before IsNot Nothing, before.WeightKg, If(inMonth.Count > 1, inMonth.First().WeightKg, CType(Nothing, Decimal?)))
                If reference.HasValue Then item.ChangeKg = item.LastKg.Value - reference.Value
            End If
            If logged.Count > 0 Then
                item.AverageKcal = CInt(Math.Round(logged.Average(Function(d) d.Kcal)))
                item.AverageBalance = CInt(Math.Round(logged.Average(Function(d) d.Kcal - d.Budget)))
            End If
            result.Add(item)
        Next
        result.Reverse()
        Return result
    End Function

End Class

Imports System.Globalization

''' <summary>
''' Calorías aproximadas de una sesión: kcal = MET × peso (kg) × horas (Compendium of Physical Activities).
''' El MET de un entrenamiento es la media de sus bloques ponderada por su tiempo estimado; el esfuerzo
''' valorado (1-10) lo ajusta un ±15 %. Sin peso en el perfil se usa DefaultWeightKg.
''' Es una estimación orientativa: nunca se muestra a otros usuarios (permitiría deducir el peso).
''' </summary>
Public NotInheritable Class CalorieEstimator

    Private Sub New()
    End Sub

    Public Const DefaultWeightKg As Decimal = 70D
    Public Const DefaultWorkoutMet As Double = 5.0

    ''' <summary>MET por tipo de bloque (TrainingBlocks.BlockType).</summary>
    Public Shared Function BlockMet(blockType As String) As Double
        Select Case If(blockType, "").Trim().ToLowerInvariant()
            Case "calentamiento" : Return 3.5
            Case "fuerza" : Return 5.0
            Case "core" : Return 3.8
            Case "metabolico", "metabólico" : Return 8.0
            Case "boxeo" : Return 7.0
            Case Else : Return DefaultWorkoutMet
        End Select
    End Function

    ''' <summary>MET del surf por intensidad: 1 suave, 2 normal, 3 intensa.</summary>
    Public Shared Function SurfMet(intensity As Integer) As Double
        Select Case intensity
            Case 1 : Return 3.0
            Case 3 : Return 5.0
            Case Else : Return 4.0
        End Select
    End Function

    ''' <summary>MET medio de un día a partir de los segundos estimados de cada tipo de bloque.</summary>
    Public Shared Function WeightedMet(secondsByBlockType As IDictionary(Of String, Double)) As Double
        If secondsByBlockType Is Nothing Then Return DefaultWorkoutMet
        Dim total = secondsByBlockType.Values.Where(Function(v) v > 0).Sum()
        If total <= 0 Then Return DefaultWorkoutMet
        Return secondsByBlockType.Where(Function(p) p.Value > 0).Sum(Function(p) BlockMet(p.Key) * p.Value) / total
    End Function

    ''' <summary>MET medio de un día con sus bloques cargados.</summary>
    Public Shared Function DayMet(blocks As IEnumerable(Of TrainingBlock)) As Double
        Dim seconds As New Dictionary(Of String, Double)(StringComparer.OrdinalIgnoreCase)
        For Each block In If(blocks, Enumerable.Empty(Of TrainingBlock)())
            For Each exercise In block.Exercises
                Dim work = If(exercise.IsTimed, exercise.Seconds.GetValueOrDefault(30), 28)
                Dim value = Math.Max(1, exercise.Sets) * CDbl(work + Math.Max(0, exercise.RestSeconds))
                Dim key = If(block.BlockType, "")
                seconds(key) = If(seconds.ContainsKey(key), seconds(key), 0) + value
            Next
        Next
        Return WeightedMet(seconds)
    End Function

    Public Shared Function EffectiveWeight(weightKg As Decimal?) As Decimal
        If weightKg.HasValue AndAlso weightKg.Value >= 25D AndAlso weightKg.Value <= 300D Then Return weightKg.Value
        Return DefaultWeightKg
    End Function

    ''' <summary>Kilocalorías redondeadas a 5.</summary>
    Public Shared Function Estimate(met As Double, weightKg As Decimal?, durationSeconds As Integer, Optional effort As Integer? = Nothing) As Integer
        If durationSeconds <= 0 OrElse met <= 0 Then Return 0
        Dim factor = 1.0
        If effort.HasValue AndAlso effort.Value >= 1 AndAlso effort.Value <= 10 Then factor = 0.85 + (effort.Value - 1) * (0.3 / 9.0)
        Dim kcal = met * CDbl(EffectiveWeight(weightKg)) * (durationSeconds / 3600.0) * factor
        Return CInt(Math.Round(kcal / 5.0)) * 5
    End Function

    Public Shared Function Text(kcal As Integer) As String
        If kcal <= 0 Then Return ""
        Return "≈ " & kcal.ToString("N0", CultureInfo.GetCultureInfo("es-ES")) & " kcal"
    End Function

End Class

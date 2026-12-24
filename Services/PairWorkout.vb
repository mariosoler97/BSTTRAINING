Imports System.Linq
Imports System.Text.RegularExpressions

''' <summary>
''' Entrenar en pareja (0.151, script 028). Cada ejercicio de un día en pareja lleva un modo:
''' - Synchro: los dos a la vez, cada uno con su material: solo si hay para los dos o no hace falta.
''' - I go, you go: primero uno y luego el otro; siempre por repeticiones, nunca por tiempo.
''' Un ejercicio por tiempo es Synchro; si no hay material para los dos, pasa a repeticiones y a turnos (PairReps).
''' - Manoplas (0.157): los ejercicios de saco, siempre por tiempo; uno las lleva y el otro pega, y en la ronda
'''   siguiente cambian. Hacen el doble de rondas (EffectiveSets) y se ven con otro nombre (Shown*), sin guardarlo.
''' El día guarda de qué material hay para los dos (TrainingDays.PairEquipmentMask); el resto se comparte.
''' </summary>
Public NotInheritable Class PairWorkout

    Public Const Synchro As Integer = 1
    Public Const IGoYouGo As Integer = 2
    Public Const Mitts As Integer = 3

    ''' <summary>Lo que se calcula que dura una serie por repeticiones (el mismo valor que EstimateMinutes).</summary>
    Public Const RepsSetSeconds As Integer = 28

    ''' <summary>Rellena el modo de cada ejercicio del día. Sin pareja, no cambia nada.</summary>
    Public Shared Sub Apply(day As TrainingDay)
        If day Is Nothing OrElse Not day.IsPair Then Return
        Dim forBoth = EquipmentInfo.Names(day.PairEquipmentMask.GetValueOrDefault())
        Dim bag = EquipmentInfo.Names(EquipmentInfo.Saco)
        For Each block In day.Blocks
            For Each exercise In block.Exercises
                If exercise.IsTimed AndAlso exercise.EquipmentNames.Any(Function(name) bag.Contains(name, StringComparer.OrdinalIgnoreCase)) Then
                    exercise.PairMode = Mitts
                    Continue For
                End If
                Dim sharesGear = exercise.EquipmentNames.Any(Function(name) Not forBoth.Contains(name, StringComparer.OrdinalIgnoreCase))
                exercise.PairSharesGear = sharesGear
                exercise.PairReps = If(exercise.IsTimed AndAlso sharesGear, CType(RepsForSeconds(exercise.Seconds.GetValueOrDefault(30)), Integer?), Nothing)
                exercise.PairMode = ModeOf(exercise, block.BlockTypeCss, sharesGear)
            Next
        Next
    End Sub

    Private Shared Function ModeOf(exercise As TrainingExercise, blockType As String, sharesGear As Boolean) As Integer
        If sharesGear Then Return IGoYouGo
        If exercise.IsTimed Then Return Synchro
        If exercise.PairChoice.HasValue Then Return If(exercise.PairChoice.Value = IGoYouGo, IGoYouGo, Synchro)
        ' Sin material que compartir: por turnos en los circuitos metabólicos, a la vez en el resto.
        Return If(blockType = "metabolico", IGoYouGo, Synchro)
    End Function

    ''' <summary>«1-2 en saco» → «1-2 con manoplas»; «Boxeo · saco» → «Boxeo · manoplas».</summary>
    Public Shared Function MittsText(text As String) As String
        Dim result = Regex.Replace(If(text, ""), "\ben (el )?saco\b", "con manoplas", RegexOptions.IgnoreCase)
        Return Regex.Replace(result, "\bsaco\b", "manoplas", RegexOptions.IgnoreCase)
    End Function

    Public Shared Function MittsInstructions(text As String) As String
        Return ("Uno lleva las manoplas y el otro pega; en la ronda siguiente, cambiáis. " &
            Regex.Replace(If(text, ""), "\b(al|el) saco\b", "al compañero", RegexOptions.IgnoreCase)).Trim()
    End Function

    ''' <summary>El mismo material con «Manoplas» en vez del saco.</summary>
    Public Shared Function MittsEquipment(names As List(Of String)) As List(Of String)
        Dim bag = EquipmentInfo.Names(EquipmentInfo.Saco)
        Return names.Select(Function(name) If(bag.Contains(name, StringComparer.OrdinalIgnoreCase), EquipmentInfo.ManoplasName, name)).
            Distinct(StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    ''' <summary>Repeticiones que sustituyen a un tiempo que no se puede hacer a la vez: una por segundo, de 10 a 100.</summary>
    Public Shared Function RepsForSeconds(seconds As Integer) As Integer
        Return Math.Max(10, Math.Min(100, seconds))
    End Function

    ''' <summary>Descanso tras la serie de los dos: mientras trabaja uno, el otro ya ha descansado.</summary>
    Public Shared Function RestAfterTurns(restSeconds As Integer) As Integer
        If restSeconds <= 10 Then Return restSeconds
        Return Math.Max(10, CInt(Math.Round((restSeconds - RepsSetSeconds) / 5.0)) * 5)
    End Function

End Class

''' <summary>
''' Bloques (0.152) y días (0.161) favoritos del propio administrador: verlos, editarlos y quitarlos sin abrir un entrenamiento.
''' La lista la carga Scripts/day-edit.js con los PageMethods de Day.aspx, que filtran por el usuario de la sesión.
''' </summary>
Public Class AdminFavorites
    Inherits AdminPage

    Protected ReadOnly Property EquipmentJson As String
        Get
            Return EquipmentInfo.ActiveJson()
        End Get
    End Property

End Class

Imports System.Globalization

''' <summary>Spot de surf de la lista propia (nombre, zona y coordenadas aproximadas en la orilla).</summary>
Public Class SurfSpot
    Public Property Key As String
    Public Property Name As String
    ''' <summary>Grupo del selector (país o país · región).</summary>
    Public Property Group As String
    Public Property Latitude As Double
    Public Property Longitude As Double
End Class

''' <summary>
''' Lista mundial de spots de surf (Surf.aspx). Es propia: nombres y coordenadas son datos geográficos
''' públicos, no se descargan de Surfline ni de ningún otro servicio. Bakio es el spot por defecto.
''' Para un sitio que no está en la lista, el usuario elige «Otro sitio» y marca el punto en el mapa.
''' </summary>
Public NotInheritable Class SurfSpots

    Private Sub New()
    End Sub

    Public Const DefaultKey As String = "bakio"
    ''' <summary>Valor del selector para un sitio que no está en la lista.</summary>
    Public Const CustomKey As String = "custom"

    Private Shared ReadOnly _all As List(Of SurfSpot) = Build()
    Private Shared ReadOnly _byKey As Dictionary(Of String, SurfSpot) =
        _all.ToDictionary(Function(s) s.Key, StringComparer.OrdinalIgnoreCase)

    Public Shared ReadOnly Property All As IReadOnlyList(Of SurfSpot)
        Get
            Return _all
        End Get
    End Property

    Public Shared Function Find(key As String) As SurfSpot
        If String.IsNullOrWhiteSpace(key) Then Return Nothing
        Dim spot As SurfSpot = Nothing
        Return If(_byKey.TryGetValue(key.Trim(), spot), spot, Nothing)
    End Function

    Public Shared ReadOnly Property DefaultSpot As SurfSpot
        Get
            Return Find(DefaultKey)
        End Get
    End Property

    ''' <summary>Lista en JSON para el mapa ([key, nombre, grupo, lat, lon]).</summary>
    Public Shared Function ToJson() As String
        Dim rows = _all.Select(Function(s) New Object() {s.Key, s.Name, s.Group,
                                                         Math.Round(s.Latitude, 4), Math.Round(s.Longitude, 4)}).ToList()
        Return New System.Web.Script.Serialization.JavaScriptSerializer().Serialize(rows)
    End Function

    Private Shared Function S(key As String, name As String, group As String, lat As Double, lon As Double) As SurfSpot
        Return New SurfSpot With {.Key = key, .Name = name, .Group = group, .Latitude = lat, .Longitude = lon}
    End Function

    Private Shared Function Build() As List(Of SurfSpot)
        Const Bizkaia = "España · Bizkaia"
        Const Gipuzkoa = "España · Gipuzkoa"
        Const Cantabria = "España · Cantabria"
        Const Asturias = "España · Asturias"
        Const Galicia = "España · Galicia"
        Const Andalucia = "España · Andalucía"
        Const Canarias = "España · Canarias"
        Return New List(Of SurfSpot) From {
            S("bakio", "Bakio", Bizkaia, 43.43, -2.8105),
            S("mundaka", "Mundaka", Bizkaia, 43.4078, -2.698),
            S("laga", "Laga", Bizkaia, 43.4092, -2.6526),
            S("ogeia", "Ogeia (Ea)", Bizkaia, 43.3866, -2.5632),
            S("lekeitio", "Lekeitio (Karraspio)", Bizkaia, 43.364, -2.495),
            S("gorliz", "Gorliz", Bizkaia, 43.4183, -2.9417),
            S("barrika", "Barrika", Bizkaia, 43.4067, -2.9789),
            S("menakoz", "Meñakoz", Bizkaia, 43.4003, -2.993),
            S("sopela", "Sopela (Arrietara)", Bizkaia, 43.3917, -3.0117),
            S("la-salvaje", "La Salvaje (Barinatxe)", Bizkaia, 43.3858, -3.0175),
            S("deba", "Deba", Gipuzkoa, 43.2978, -2.356),
            S("zumaia", "Zumaia (Itzurun)", Gipuzkoa, 43.301, -2.26),
            S("zarautz", "Zarautz", Gipuzkoa, 43.286, -2.17),
            S("zurriola", "Donostia (Zurriola)", Gipuzkoa, 43.326, -1.975),
            S("berria", "Berria (Santoña)", Cantabria, 43.458, -3.465),
            S("somo", "Somo", Cantabria, 43.4565, -3.7468),
            S("liencres", "Liencres (Valdearenas)", Cantabria, 43.453, -3.955),
            S("los-locos", "Los Locos (Suances)", Cantabria, 43.435, -4.04),
            S("oyambre", "Oyambre", Cantabria, 43.39, -4.34),
            S("vega", "Vega (Ribadesella)", Asturias, 43.487, -5.133),
            S("rodiles", "Rodiles", Asturias, 43.533, -5.375),
            S("gijon", "Gijón (San Lorenzo)", Asturias, 43.542, -5.655),
            S("xago", "Xagó", Asturias, 43.603, -5.92),
            S("salinas", "Salinas", Asturias, 43.577, -5.96),
            S("tapia", "Tapia de Casariego", Asturias, 43.57, -6.945),
            S("pantin", "Pantín", Galicia, 43.639, -8.11),
            S("doninos", "Doniños", Galicia, 43.493, -8.31),
            S("razo", "Razo", Galicia, 43.296, -8.705),
            S("a-lanzada", "A Lanzada", Galicia, 42.444, -8.876),
            S("patos", "Patos (Nigrán)", Galicia, 42.166, -8.824),
            S("el-palmar", "El Palmar", Andalucia, 36.237, -6.072),
            S("tarifa", "Tarifa (Los Lances)", Andalucia, 36.025, -5.63),
            S("el-quemao", "El Quemao (Lanzarote)", Canarias, 29.118, -13.659),
            S("famara", "Famara (Lanzarote)", Canarias, 29.115, -13.56),
            S("lobos", "Isla de Lobos (Fuerteventura)", Canarias, 28.748, -13.82),
            S("corralejo", "Corralejo (Fuerteventura)", Canarias, 28.73, -13.88),
            S("el-confital", "El Confital (Gran Canaria)", Canarias, 28.16, -15.438),
            S("las-canteras", "Las Canteras (Gran Canaria)", Canarias, 28.14, -15.435),
            S("el-medano", "El Médano (Tenerife)", Canarias, 28.046, -16.538),
            S("las-americas", "Las Américas (Tenerife)", Canarias, 28.057, -16.732),
            S("hendaye", "Hendaye", "Francia", 43.372, -1.77),
            S("guethary", "Guéthary (Parlementia)", "Francia", 43.427, -1.613),
            S("cote-des-basques", "Biarritz (Côte des Basques)", "Francia", 43.479, -1.568),
            S("grande-plage", "Biarritz (Grande Plage)", "Francia", 43.4845, -1.5585),
            S("anglet", "Anglet (Les Cavaliers)", "Francia", 43.515, -1.53),
            S("capbreton", "Capbreton", "Francia", 43.64, -1.45),
            S("hossegor", "Hossegor (La Gravière)", "Francia", 43.672, -1.444),
            S("seignosse", "Seignosse (Les Estagnots)", "Francia", 43.697, -1.44),
            S("lacanau", "Lacanau", "Francia", 45.002, -1.202),
            S("espinho", "Espinho", "Portugal", 41.008, -8.645),
            S("matosinhos", "Matosinhos", "Portugal", 41.176, -8.693),
            S("nazare", "Nazaré (Praia do Norte)", "Portugal", 39.606, -9.079),
            S("baleal", "Baleal (Peniche)", "Portugal", 39.376, -9.34),
            S("supertubos", "Supertubos (Peniche)", "Portugal", 39.345, -9.364),
            S("coxos", "Coxos (Ericeira)", "Portugal", 39.001, -9.424),
            S("ribeira-dilhas", "Ribeira d'Ilhas (Ericeira)", "Portugal", 38.988, -9.42),
            S("carcavelos", "Carcavelos", "Portugal", 38.677, -9.336),
            S("caparica", "Costa da Caparica", "Portugal", 38.64, -9.238),
            S("arrifana", "Arrifana", "Portugal", 37.294, -8.866),
            S("sagres", "Sagres (Tonel)", "Portugal", 37.006, -8.945),
            S("fistral", "Newquay (Fistral)", "Reino Unido", 50.417, -5.103),
            S("croyde", "Croyde", "Reino Unido", 51.131, -4.242),
            S("thurso", "Thurso East", "Reino Unido", 58.596, -3.507),
            S("bundoran", "Bundoran (The Peak)", "Irlanda", 54.479, -8.281),
            S("mullaghmore", "Mullaghmore", "Irlanda", 54.471, -8.45),
            S("lahinch", "Lahinch", "Irlanda", 52.934, -9.35),
            S("unstad", "Unstad (Lofoten)", "Noruega", 68.268, 13.58),
            S("varazze", "Varazze", "Italia", 44.357, 8.577),
            S("capo-mannu", "Capo Mannu (Cerdeña)", "Italia", 40.03, 8.38),
            S("anchor-point", "Anchor Point (Taghazout)", "Marruecos", 30.548, -9.724),
            S("imsouane", "Imsouane", "Marruecos", 30.841, -9.823),
            S("safi", "Safi", "Marruecos", 32.32, -9.256),
            S("ngor", "Ngor (Dakar)", "Senegal", 14.75, -17.515),
            S("jeffreys-bay", "Jeffreys Bay (Supertubes)", "Sudáfrica", -34.031, 24.931),
            S("muizenberg", "Muizenberg (Ciudad del Cabo)", "Sudáfrica", -34.109, 18.471),
            S("durban", "Durban (North Beach)", "Sudáfrica", -29.853, 31.038),
            S("saint-leu", "Saint-Leu (Reunión)", "Océano Índico", -21.17, 55.286),
            S("tamarin", "Tamarin (Mauricio)", "Océano Índico", -20.325, 57.37),
            S("pasta-point", "Pasta Point (Maldivas)", "Océano Índico", 4.303, 73.585),
            S("arugam-bay", "Arugam Bay", "Sri Lanka", 6.84, 81.837),
            S("uluwatu", "Uluwatu (Bali)", "Indonesia", -8.815, 115.087),
            S("padang-padang", "Padang Padang (Bali)", "Indonesia", -8.811, 115.1),
            S("canggu", "Canggu (Bali)", "Indonesia", -8.655, 115.124),
            S("kuta-bali", "Kuta (Bali)", "Indonesia", -8.718, 115.169),
            S("keramas", "Keramas (Bali)", "Indonesia", -8.59, 115.34),
            S("g-land", "G-Land (Java)", "Indonesia", -8.73, 114.353),
            S("desert-point", "Desert Point (Lombok)", "Indonesia", -8.747, 115.824),
            S("lagundri", "Lagundri (Nias)", "Indonesia", 0.567, 97.75),
            S("cloud-9", "Cloud 9 (Siargao)", "Filipinas", 9.813, 126.166),
            S("ichinomiya", "Ichinomiya (Chiba)", "Japón", 35.37, 140.39),
            S("kugenuma", "Shonan (Kugenuma)", "Japón", 35.315, 139.472),
            S("snapper-rocks", "Snapper Rocks", "Australia", -28.164, 153.55),
            S("kirra", "Kirra", "Australia", -28.167, 153.525),
            S("burleigh", "Burleigh Heads", "Australia", -28.088, 153.455),
            S("noosa", "Noosa", "Australia", -26.383, 153.09),
            S("byron-bay", "Byron Bay (The Pass)", "Australia", -28.637, 153.628),
            S("manly", "Manly (Sídney)", "Australia", -33.797, 151.288),
            S("bondi", "Bondi (Sídney)", "Australia", -33.891, 151.278),
            S("bells-beach", "Bells Beach", "Australia", -38.37, 144.281),
            S("margaret-river", "Margaret River", "Australia", -33.975, 114.985),
            S("raglan", "Raglan (Manu Bay)", "Nueva Zelanda", -37.82, 174.815),
            S("piha", "Piha", "Nueva Zelanda", -36.955, 174.468),
            S("cloudbreak", "Cloudbreak", "Fiyi", -17.877, 177.188),
            S("teahupoo", "Teahupo'o", "Polinesia Francesa", -17.869, -149.256),
            S("pipeline", "Pipeline (Oahu)", "Hawái", 21.665, -158.053),
            S("sunset-beach", "Sunset Beach (Oahu)", "Hawái", 21.678, -158.041),
            S("waimea", "Waimea Bay (Oahu)", "Hawái", 21.642, -158.066),
            S("waikiki", "Waikiki (Oahu)", "Hawái", 21.276, -157.827),
            S("jaws", "Jaws / Peʻahi (Maui)", "Hawái", 20.942, -156.297),
            S("honolua", "Honolua Bay (Maui)", "Hawái", 21.014, -156.638),
            S("mavericks", "Mavericks", "Estados Unidos", 37.493, -122.5),
            S("ocean-beach-sf", "Ocean Beach (San Francisco)", "Estados Unidos", 37.759, -122.511),
            S("steamer-lane", "Steamer Lane (Santa Cruz)", "Estados Unidos", 36.951, -122.026),
            S("rincon", "Rincon", "Estados Unidos", 34.373, -119.478),
            S("malibu", "Malibu (Surfrider)", "Estados Unidos", 34.035, -118.679),
            S("huntington", "Huntington Beach", "Estados Unidos", 33.655, -118.005),
            S("trestles", "Trestles", "Estados Unidos", 33.382, -117.589),
            S("blacks", "Black's Beach (San Diego)", "Estados Unidos", 32.889, -117.253),
            S("cape-hatteras", "Cape Hatteras", "Estados Unidos", 35.223, -75.53),
            S("sayulita", "Sayulita", "México", 20.869, -105.441),
            S("puerto-escondido", "Puerto Escondido (Zicatela)", "México", 15.857, -97.061),
            S("punta-roca", "Punta Roca (La Libertad)", "El Salvador", 13.484, -89.322),
            S("popoyo", "Popoyo", "Nicaragua", 11.456, -86.111),
            S("santa-teresa", "Santa Teresa", "Costa Rica", 9.646, -85.169),
            S("playa-hermosa-cr", "Playa Hermosa (Jacó)", "Costa Rica", 9.565, -84.59),
            S("pavones", "Pavones", "Costa Rica", 8.392, -83.14),
            S("santa-catalina", "Santa Catalina", "Panamá", 7.63, -81.25),
            S("montanita", "Montañita", "Ecuador", -1.827, -80.757),
            S("mancora", "Máncora", "Perú", -4.106, -81.048),
            S("chicama", "Chicama", "Perú", -7.703, -79.444),
            S("punta-de-lobos", "Punta de Lobos (Pichilemu)", "Chile", -34.425, -72.043),
            S("noronha", "Fernando de Noronha", "Brasil", -3.846, -32.44),
            S("itacare", "Itacaré", "Brasil", -14.278, -38.996),
            S("saquarema", "Saquarema (Itaúna)", "Brasil", -22.936, -42.484),
            S("joaquina", "Joaquina (Florianópolis)", "Brasil", -27.629, -48.449),
            S("punta-del-este", "Punta del Este (La Barra)", "Uruguay", -34.91, -54.87),
            S("mar-del-plata", "Mar del Plata", "Argentina", -38.005, -57.542)
        }
    End Function

End Class

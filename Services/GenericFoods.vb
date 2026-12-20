Imports System.Globalization

''' <summary>
''' Alimentos básicos sin marca (fruta, verdura, carne, pescado, cereales…), con valores medios por 100 g
''' aproximados de tablas de composición (BEDCA / USDA). Open Food Facts casi solo tiene productos envasados,
''' así que esta lista propia cubre lo que se compra a granel. Vive en memoria; al usarse se guarda una
''' copia en FoodProducts (Source = generic) para que salga en «Recientes».
''' </summary>
Public NotInheritable Class GenericFoods

    Private Sub New()
    End Sub

    Public Const Source As String = "generic"

    Private Shared ReadOnly _all As New Lazy(Of List(Of FoodProduct))(AddressOf Build)

    Public Shared ReadOnly Property All As List(Of FoodProduct)
        Get
            Return _all.Value
        End Get
    End Property

    Public Shared Function Find(key As String) As FoodProduct
        If String.IsNullOrWhiteSpace(key) Then Return Nothing
        Return All.FirstOrDefault(Function(f) String.Equals(f.SourceKey, key, StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>Alimentos cuyo nombre contiene todas las palabras buscadas (sin tildes ni mayúsculas).</summary>
    Public Shared Function Search(query As String, take As Integer) As List(Of FoodProduct)
        Dim words = FoodText.Words(query)
        If words.Count = 0 Then Return New List(Of FoodProduct)
        Return All.Where(Function(f)
                             Dim name = FoodText.Normalize(f.Name)
                             Return words.All(Function(w) name.Contains(w))
                         End Function) _
                  .OrderBy(Function(f) If(FoodText.Normalize(f.Name).StartsWith(words(0), StringComparison.Ordinal), 0, 1)) _
                  .ThenBy(Function(f) f.Name.Length) _
                  .Take(take).ToList()
    End Function

    Private Shared Function Build() As List(Of FoodProduct)
        Dim list As New List(Of FoodProduct)
        ' clave, nombre, kcal, proteínas, hidratos, grasas, fibra, gramos de una ración/unidad, texto de la ración
        Dim add = Sub(key As String, name As String, kcal As Decimal, protein As Decimal, carbs As Decimal, fat As Decimal,
                      fiber As Decimal, serving As Decimal, servingText As String)
                      list.Add(New FoodProduct With {
                          .Key = "g:" & key, .Source = Source, .SourceKey = key, .Name = name,
                          .Kcal = kcal, .Protein = protein, .Carbs = carbs, .Fat = fat, .Fiber = fiber,
                          .ServingGrams = If(serving > 0, serving, CType(Nothing, Decimal?)),
                          .ServingText = If(serving > 0, servingText, Nothing)})
                  End Sub

        ' Fruta
        add("manzana", "Manzana", 52D, 0.3D, 13.8D, 0.2D, 2.4D, 180D, "1 manzana mediana")
        add("platano", "Plátano", 89D, 1.1D, 22.8D, 0.3D, 2.6D, 120D, "1 plátano sin piel")
        add("naranja", "Naranja", 47D, 0.9D, 11.8D, 0.1D, 2.4D, 150D, "1 naranja sin piel")
        add("mandarina", "Mandarina", 53D, 0.8D, 13.3D, 0.3D, 1.8D, 70D, "1 mandarina")
        add("pera", "Pera", 57D, 0.4D, 15.2D, 0.1D, 3.1D, 170D, "1 pera mediana")
        add("fresas", "Fresas", 32D, 0.7D, 7.7D, 0.3D, 2D, 150D, "1 cuenco")
        add("uvas", "Uvas", 69D, 0.7D, 18.1D, 0.2D, 0.9D, 100D, "1 racimo pequeño")
        add("kiwi", "Kiwi", 61D, 1.1D, 14.7D, 0.5D, 3D, 75D, "1 kiwi")
        add("sandia", "Sandía", 30D, 0.6D, 7.6D, 0.2D, 0.4D, 300D, "1 tajada")
        add("melon", "Melón", 34D, 0.8D, 8.2D, 0.2D, 0.9D, 250D, "1 tajada")
        add("pina", "Piña", 50D, 0.5D, 13.1D, 0.1D, 1.4D, 150D, "2 rodajas")
        add("melocoton", "Melocotón", 39D, 0.9D, 9.5D, 0.3D, 1.5D, 150D, "1 melocotón")
        add("arandanos", "Arándanos", 57D, 0.7D, 14.5D, 0.3D, 2.4D, 100D, "1 cuenco pequeño")
        add("aguacate", "Aguacate", 160D, 2D, 8.5D, 14.7D, 6.7D, 100D, "medio aguacate")
        add("datiles", "Dátiles", 282D, 2.5D, 75D, 0.4D, 8D, 8D, "1 dátil")

        ' Verdura y hortalizas
        add("tomate", "Tomate", 18D, 0.9D, 3.9D, 0.2D, 1.2D, 120D, "1 tomate mediano")
        add("lechuga", "Lechuga", 15D, 1.4D, 2.9D, 0.2D, 1.3D, 80D, "1 plato de ensalada")
        add("zanahoria", "Zanahoria", 41D, 0.9D, 9.6D, 0.2D, 2.8D, 70D, "1 zanahoria")
        add("brocoli", "Brócoli cocido", 35D, 2.4D, 7.2D, 0.4D, 3.3D, 150D, "1 plato")
        add("calabacin", "Calabacín", 17D, 1.2D, 3.1D, 0.3D, 1D, 200D, "1 calabacín")
        add("espinacas", "Espinacas", 23D, 2.9D, 3.6D, 0.4D, 2.2D, 100D, "1 plato")
        add("pimiento-rojo", "Pimiento rojo", 31D, 1D, 6D, 0.3D, 2.1D, 150D, "1 pimiento")
        add("cebolla", "Cebolla", 40D, 1.1D, 9.3D, 0.1D, 1.7D, 110D, "1 cebolla")
        add("pepino", "Pepino", 15D, 0.7D, 3.6D, 0.1D, 0.5D, 200D, "1 pepino")
        add("champinones", "Champiñones", 22D, 3.1D, 3.3D, 0.3D, 1D, 100D, "1 ración")
        add("judias-verdes", "Judías verdes cocidas", 35D, 1.9D, 7.9D, 0.3D, 3.2D, 150D, "1 plato")
        add("patata-cocida", "Patata cocida", 87D, 1.9D, 20D, 0.1D, 1.8D, 200D, "1 patata mediana")
        add("patatas-fritas", "Patatas fritas (caseras)", 312D, 3.4D, 41D, 15D, 3.8D, 150D, "1 ración")
        add("boniato", "Boniato asado", 90D, 2D, 20.7D, 0.2D, 3.3D, 150D, "1 boniato pequeño")

        ' Cereales, pan y pasta
        add("arroz-cocido", "Arroz blanco cocido", 130D, 2.7D, 28.2D, 0.3D, 0.4D, 200D, "1 plato")
        add("arroz-crudo", "Arroz blanco (crudo)", 360D, 6.6D, 79D, 0.6D, 1.3D, 80D, "1 ración en crudo")
        add("arroz-integral-cocido", "Arroz integral cocido", 123D, 2.7D, 25.6D, 1D, 1.6D, 200D, "1 plato")
        add("pasta-cocida", "Pasta cocida", 157D, 5.8D, 30.9D, 0.9D, 1.8D, 200D, "1 plato")
        add("pasta-cruda", "Pasta (cruda)", 371D, 13D, 75D, 1.5D, 3.2D, 80D, "1 ración en crudo")
        add("pan-blanco", "Pan blanco (barra)", 265D, 8.5D, 51D, 3.2D, 2.7D, 40D, "1 trozo de barra")
        add("pan-integral", "Pan integral", 247D, 13D, 41D, 3.4D, 7D, 40D, "1 rebanada gruesa")
        add("pan-molde", "Pan de molde", 265D, 8D, 49D, 4D, 3D, 25D, "1 rebanada")
        add("avena", "Copos de avena", 379D, 13.2D, 67.7D, 6.5D, 10.1D, 40D, "1 ración")
        add("quinoa-cocida", "Quinoa cocida", 120D, 4.4D, 21.3D, 1.9D, 2.8D, 180D, "1 plato")
        add("cuscus-cocido", "Cuscús cocido", 112D, 3.8D, 23.2D, 0.2D, 1.4D, 180D, "1 plato")
        add("tortita-maiz", "Tortitas de maíz", 384D, 8D, 81D, 2.5D, 4D, 8D, "1 tortita")

        ' Legumbres
        add("lentejas-cocidas", "Lentejas cocidas", 116D, 9D, 20.1D, 0.4D, 7.9D, 250D, "1 plato")
        add("garbanzos-cocidos", "Garbanzos cocidos", 164D, 8.9D, 27.4D, 2.6D, 7.6D, 250D, "1 plato")
        add("alubias-cocidas", "Alubias cocidas", 127D, 8.7D, 22.8D, 0.5D, 6.4D, 250D, "1 plato")
        add("hummus", "Hummus", 166D, 7.9D, 14.3D, 9.6D, 6D, 30D, "2 cucharadas")

        ' Carne, pescado y huevos
        add("pechuga-pollo", "Pechuga de pollo a la plancha", 165D, 31D, 0D, 3.6D, 0D, 150D, "1 filete")
        add("muslo-pollo", "Muslo de pollo asado (sin piel)", 177D, 24D, 0D, 8.6D, 0D, 120D, "1 muslo")
        add("pavo", "Pechuga de pavo a la plancha", 135D, 30D, 0D, 1.5D, 0D, 150D, "1 filete")
        add("ternera", "Filete de ternera a la plancha", 190D, 29D, 0D, 8D, 0D, 150D, "1 filete")
        add("carne-picada", "Carne picada de vacuno (cocinada)", 250D, 26D, 0D, 16D, 0D, 125D, "1 ración")
        add("lomo-cerdo", "Lomo de cerdo a la plancha", 180D, 30D, 0D, 6.5D, 0D, 150D, "1 filete")
        add("jamon-serrano", "Jamón serrano", 241D, 31D, 0D, 13D, 0D, 30D, "3 lonchas")
        add("jamon-cocido", "Jamón cocido / york", 110D, 18D, 1.5D, 3.5D, 0D, 15D, "1 loncha")
        add("huevo", "Huevo", 143D, 12.6D, 0.7D, 9.5D, 0D, 60D, "1 huevo (sin cáscara)")
        add("clara-huevo", "Clara de huevo", 52D, 10.9D, 0.7D, 0.2D, 0D, 33D, "1 clara")
        add("tortilla-patata", "Tortilla de patata", 160D, 6.5D, 11D, 10D, 1D, 120D, "1 pincho")
        add("salmon", "Salmón a la plancha", 206D, 22D, 0D, 13D, 0D, 150D, "1 lomo")
        add("merluza", "Merluza a la plancha", 90D, 18D, 0D, 1.8D, 0D, 150D, "1 filete")
        add("atun-natural", "Atún al natural (lata)", 116D, 26D, 0D, 1D, 0D, 52D, "1 lata escurrida")
        add("atun-aceite", "Atún en aceite (escurrido)", 198D, 29D, 0D, 8D, 0D, 52D, "1 lata escurrida")
        add("gambas", "Gambas cocidas", 99D, 24D, 0.2D, 0.3D, 0D, 100D, "1 ración")
        add("sardinas", "Sardinas a la plancha", 208D, 25D, 0D, 11.5D, 0D, 100D, "3 sardinas")

        ' Lácteos y bebidas vegetales
        add("leche-entera", "Leche entera", 64D, 3.2D, 4.7D, 3.6D, 0D, 250D, "1 vaso")
        add("leche-semi", "Leche semidesnatada", 47D, 3.3D, 4.8D, 1.6D, 0D, 250D, "1 vaso")
        add("leche-desnatada", "Leche desnatada", 35D, 3.4D, 4.9D, 0.1D, 0D, 250D, "1 vaso")
        add("bebida-avena", "Bebida de avena", 45D, 1D, 7D, 1.4D, 0.8D, 250D, "1 vaso")
        add("yogur-natural", "Yogur natural", 61D, 3.5D, 4.7D, 3.3D, 0D, 125D, "1 yogur")
        add("yogur-griego", "Yogur griego natural", 115D, 3.5D, 4D, 10D, 0D, 125D, "1 yogur")
        add("skyr", "Skyr natural", 63D, 11D, 4D, 0.2D, 0D, 150D, "1 tarrina")
        add("queso-fresco", "Queso fresco (tipo Burgos)", 174D, 12D, 3D, 13D, 0D, 60D, "1 porción")
        add("queso-curado", "Queso curado", 390D, 26D, 0.5D, 32D, 0D, 30D, "3 lonchas finas")
        add("requeson", "Requesón", 98D, 11D, 3.4D, 4.3D, 0D, 100D, "1 tarrina")

        ' Grasas, frutos secos y otros
        add("aceite-oliva", "Aceite de oliva", 884D, 0D, 0D, 100D, 0D, 10D, "1 cucharada")
        add("mantequilla", "Mantequilla", 717D, 0.9D, 0.1D, 81D, 0D, 10D, "1 porción")
        add("almendras", "Almendras", 579D, 21D, 21.6D, 49.9D, 12.5D, 30D, "1 puñado")
        add("nueces", "Nueces", 654D, 15.2D, 13.7D, 65.2D, 6.7D, 30D, "1 puñado")
        add("cacahuetes", "Cacahuetes tostados", 585D, 24D, 16D, 49D, 8D, 30D, "1 puñado")
        add("crema-cacahuete", "Crema de cacahuete", 588D, 25D, 20D, 50D, 6D, 15D, "1 cucharada")
        add("chocolate-negro", "Chocolate negro 70 %", 580D, 8D, 36D, 42D, 11D, 20D, "2 onzas")
        add("miel", "Miel", 304D, 0.3D, 82D, 0D, 0.2D, 20D, "1 cucharada")
        add("azucar", "Azúcar", 400D, 0D, 100D, 0D, 0D, 8D, "1 sobre")
        add("proteina-suero", "Proteína en polvo (suero)", 380D, 78D, 7D, 5D, 0D, 30D, "1 cacito")

        ' Bebidas
        add("cafe-solo", "Café solo", 2D, 0.1D, 0D, 0D, 0D, 50D, "1 taza")
        add("cafe-con-leche", "Café con leche (semidesnatada)", 35D, 2.4D, 3.5D, 1.2D, 0D, 200D, "1 taza")
        add("zumo-naranja", "Zumo de naranja natural", 45D, 0.7D, 10.4D, 0.2D, 0.2D, 200D, "1 vaso")
        add("refresco-cola", "Refresco de cola", 42D, 0D, 10.6D, 0D, 0D, 330D, "1 lata")
        add("cerveza", "Cerveza", 43D, 0.5D, 3.6D, 0D, 0D, 330D, "1 tercio")
        add("vino-tinto", "Vino tinto", 85D, 0.1D, 2.6D, 0D, 0D, 150D, "1 copa")

        ' Platos habituales
        add("pizza", "Pizza margarita", 266D, 11D, 33D, 10D, 2.3D, 125D, "1 porción grande")
        add("hamburguesa", "Hamburguesa con pan", 254D, 13D, 25D, 11D, 1.5D, 200D, "1 hamburguesa")
        add("croquetas", "Croquetas de jamón", 230D, 8D, 22D, 12D, 1D, 30D, "1 croqueta")
        add("paella", "Paella mixta", 160D, 8D, 21D, 5D, 0.8D, 300D, "1 plato")
        add("ensalada-mixta", "Ensalada mixta (con atún y aceite)", 95D, 5D, 4D, 6.5D, 1.5D, 250D, "1 plato")
        add("bocadillo-jamon", "Bocadillo de jamón serrano", 255D, 14D, 33D, 7D, 2D, 150D, "1 bocadillo")
        add("galletas-maria", "Galletas María", 436D, 7D, 74D, 12D, 2.5D, 6D, "1 galleta")
        add("croissant", "Cruasán", 406D, 8D, 46D, 21D, 2.6D, 60D, "1 cruasán")

        ' --- Lo habitual en los supermercados de España (valores medios; para un producto concreto, mejor su código de barras) ---

        ' Más fruta y verdura
        add("cerezas", "Cerezas", 63D, 1.1D, 16D, 0.2D, 2.1D, 100D, "1 puñado")
        add("mango", "Mango", 60D, 0.8D, 15D, 0.4D, 1.6D, 200D, "1 mango sin piel")
        add("ciruela", "Ciruela", 46D, 0.7D, 11.4D, 0.3D, 1.4D, 60D, "1 ciruela")
        add("higos", "Higos", 74D, 0.8D, 19.2D, 0.3D, 2.9D, 50D, "1 higo")
        add("granada", "Granada", 83D, 1.7D, 18.7D, 1.2D, 4D, 150D, "media granada")
        add("frambuesas", "Frambuesas", 52D, 1.2D, 11.9D, 0.7D, 6.5D, 125D, "1 tarrina")
        add("nectarina", "Nectarina", 44D, 1.1D, 10.6D, 0.3D, 1.7D, 150D, "1 nectarina")
        add("caqui", "Caqui", 70D, 0.6D, 18.6D, 0.2D, 3.6D, 200D, "1 caqui")
        add("pimiento-verde", "Pimiento verde", 20D, 0.9D, 4.6D, 0.2D, 1.7D, 150D, "1 pimiento")
        add("berenjena", "Berenjena", 25D, 1D, 5.9D, 0.2D, 3D, 250D, "1 berenjena")
        add("coliflor", "Coliflor cocida", 23D, 1.8D, 4.1D, 0.5D, 2.3D, 150D, "1 plato")
        add("alcachofa", "Alcachofas cocidas", 53D, 2.9D, 11.4D, 0.3D, 8.6D, 120D, "3 alcachofas")
        add("esparragos-trigueros", "Espárragos trigueros", 20D, 2.2D, 3.9D, 0.1D, 2.1D, 125D, "1 manojo pequeño")
        add("esparragos-bote", "Espárragos blancos (bote)", 19D, 2D, 2.5D, 0.3D, 1.5D, 90D, "1 ración escurrida")
        add("guisantes", "Guisantes cocidos", 84D, 5.4D, 15.6D, 0.2D, 5.5D, 150D, "1 ración")
        add("maiz-dulce", "Maíz dulce (lata)", 86D, 3.2D, 16D, 1.2D, 2.4D, 70D, "1 lata pequeña escurrida")
        add("ensalada-bolsa", "Ensalada de bolsa (mezcla)", 17D, 1.3D, 2.4D, 0.2D, 1.8D, 100D, "1 plato")
        add("tomate-frito", "Tomate frito", 80D, 1.5D, 10D, 3.5D, 1.5D, 50D, "2-3 cucharadas")
        add("pisto", "Pisto", 70D, 1.4D, 7D, 4D, 2D, 200D, "1 ración")
        add("aceitunas", "Aceitunas verdes", 145D, 1D, 3.8D, 15.3D, 3.3D, 30D, "10 aceitunas")
        add("pepinillos", "Pepinillos en vinagre", 15D, 0.5D, 2.5D, 0.2D, 1D, 40D, "4 pepinillos")

        ' Cereales, panadería y desayuno
        add("pan-pueblo", "Pan de pueblo / hogaza", 250D, 8.5D, 50D, 1.5D, 3D, 50D, "1 rebanada")
        add("pan-molde-integral", "Pan de molde integral", 245D, 10D, 41D, 3.5D, 7D, 30D, "1 rebanada")
        add("picos", "Picos de pan", 410D, 11D, 72D, 8D, 4D, 20D, "1 puñado")
        add("pan-tostado", "Pan tostado / biscotes", 400D, 11D, 73D, 6D, 4D, 8D, "1 rebanada")
        add("tortilla-trigo", "Tortilla de trigo (wrap)", 300D, 8.5D, 50D, 7D, 2.5D, 60D, "1 tortilla grande")
        add("arroz-basmati-cocido", "Arroz basmati cocido", 121D, 3.5D, 25D, 0.4D, 0.4D, 200D, "1 plato")
        add("fideos-cocidos", "Fideos cocidos", 150D, 5.3D, 30D, 0.8D, 1.6D, 200D, "1 plato")
        add("gnocchi", "Ñoquis de patata", 150D, 3.5D, 32D, 0.5D, 2D, 200D, "1 plato")
        add("cereales-maiz", "Copos de maíz (cereales)", 378D, 7D, 84D, 0.9D, 3D, 30D, "1 cuenco")
        add("cereales-chocolate", "Cereales de chocolate", 390D, 8D, 78D, 3.5D, 6D, 30D, "1 cuenco")
        add("muesli", "Muesli", 360D, 9.5D, 64D, 6D, 8D, 45D, "1 cuenco")
        add("granola", "Granola", 450D, 9D, 64D, 17D, 7D, 45D, "1 cuenco")
        add("magdalenas", "Magdalenas", 440D, 6D, 52D, 23D, 1.2D, 30D, "1 magdalena")
        add("donut", "Dónut glaseado", 420D, 6D, 49D, 22D, 1.5D, 50D, "1 dónut")
        add("palmera-chocolate", "Palmera de chocolate", 510D, 6D, 52D, 31D, 2.5D, 90D, "1 palmera")
        add("ensaimada", "Ensaimada", 410D, 7D, 50D, 20D, 1.5D, 70D, "1 ensaimada")
        add("churros", "Churros", 360D, 4.6D, 41D, 20D, 1.5D, 20D, "1 churro")
        add("galletas-digestive", "Galletas digestive", 475D, 7D, 63D, 21D, 3.5D, 15D, "1 galleta")
        add("galletas-chocolate", "Galletas rellenas de chocolate", 480D, 5.5D, 68D, 20D, 3D, 11D, "1 galleta")
        add("bizcocho", "Bizcocho casero", 380D, 6D, 52D, 16D, 1D, 60D, "1 porción")
        add("cacao-soluble", "Cacao soluble azucarado", 380D, 6D, 80D, 3D, 6D, 15D, "1 cucharada colmada")
        add("mermelada", "Mermelada", 250D, 0.4D, 62D, 0.1D, 1D, 20D, "1 cucharada")
        add("crema-cacao", "Crema de cacao y avellanas", 540D, 6D, 57D, 31D, 3D, 15D, "1 cucharada")

        ' Legumbres y conservas
        add("lentejas-bote", "Lentejas cocidas (bote)", 90D, 7D, 13D, 0.5D, 4D, 200D, "medio bote escurrido")
        add("garbanzos-bote", "Garbanzos cocidos (bote)", 120D, 7D, 16D, 2.5D, 5D, 200D, "medio bote escurrido")
        add("alubias-bote", "Alubias cocidas (bote)", 90D, 6.5D, 12D, 0.5D, 6D, 200D, "medio bote escurrido")
        add("caballa-aceite", "Caballa en aceite (lata)", 250D, 22D, 0D, 18D, 0D, 85D, "1 lata escurrida")
        add("sardinillas-aceite", "Sardinillas en aceite (lata)", 220D, 24D, 0D, 14D, 0D, 60D, "1 lata escurrida")
        add("mejillones-escabeche", "Mejillones en escabeche", 175D, 16D, 3D, 11D, 0D, 70D, "1 lata escurrida")
        add("berberechos", "Berberechos al natural", 60D, 12D, 1.5D, 0.7D, 0D, 60D, "1 lata escurrida")
        add("bonito-aceite", "Bonito del norte en aceite", 200D, 26D, 0D, 10.5D, 0D, 80D, "1 lata escurrida")
        add("surimi", "Palitos de surimi", 95D, 7D, 14D, 1D, 0D, 15D, "1 palito")
        add("gulas", "Gulas", 110D, 13D, 6D, 3.5D, 0D, 100D, "1 ración")

        ' Carne, embutido y pescado
        add("pechuga-pavo-fiambre", "Fiambre de pechuga de pavo", 95D, 18D, 2D, 1.5D, 0D, 15D, "1 loncha")
        add("chorizo", "Chorizo curado", 455D, 24D, 2D, 39D, 0D, 30D, "6 rodajas")
        add("salchichon", "Salchichón", 420D, 26D, 1.5D, 35D, 0D, 30D, "6 rodajas")
        add("fuet", "Fuet", 450D, 28D, 1D, 37D, 0D, 30D, "8 rodajas")
        add("lomo-embuchado", "Lomo embuchado", 250D, 40D, 1D, 9.5D, 0D, 30D, "6 lonchas")
        add("jamon-iberico", "Jamón ibérico", 375D, 31D, 0D, 28D, 0D, 30D, "3 lonchas")
        add("mortadela", "Mortadela", 310D, 14D, 2D, 27D, 0D, 20D, "1 loncha")
        add("bacon", "Bacón (beicon)", 400D, 14D, 1D, 38D, 0D, 20D, "2 tiras")
        add("salchichas-frankfurt", "Salchichas tipo Frankfurt", 270D, 12D, 2.5D, 23D, 0D, 40D, "1 salchicha")
        add("salchichas-frescas", "Salchichas frescas de cerdo", 290D, 15D, 1.5D, 25D, 0D, 50D, "1 salchicha")
        add("hamburguesa-vacuno", "Hamburguesa de vacuno (cruda)", 230D, 18D, 1.5D, 17D, 0D, 115D, "1 hamburguesa")
        add("hamburguesa-pollo", "Hamburguesa de pollo (cruda)", 160D, 17D, 3D, 9D, 0D, 110D, "1 hamburguesa")
        add("albondigas", "Albóndigas en salsa", 200D, 11D, 7D, 14D, 0.5D, 200D, "1 ración")
        add("secreto-iberico", "Secreto ibérico a la plancha", 330D, 25D, 0D, 25D, 0D, 150D, "1 ración")
        add("chuleta-cerdo", "Chuleta de cerdo a la plancha", 230D, 27D, 0D, 13.5D, 0D, 150D, "1 chuleta")
        add("cordero", "Chuletillas de cordero", 290D, 24D, 0D, 21D, 0D, 150D, "4 chuletillas")
        add("conejo", "Conejo guisado", 175D, 28D, 0D, 7D, 0D, 150D, "1 ración")
        add("pollo-asado", "Pollo asado (con piel)", 215D, 25D, 0D, 12.5D, 0D, 200D, "un cuarto de pollo")
        add("nuggets", "Nuggets de pollo", 270D, 14D, 17D, 16D, 1D, 20D, "1 nugget")
        add("san-jacobo", "San Jacobo", 270D, 13D, 18D, 16D, 1D, 110D, "1 san jacobo")
        add("bacalao", "Bacalao (desalado, cocinado)", 105D, 23D, 0D, 0.9D, 0D, 150D, "1 lomo")
        add("dorada", "Dorada a la plancha", 140D, 23D, 0D, 5D, 0D, 200D, "1 dorada limpia")
        add("lubina", "Lubina a la plancha", 125D, 24D, 0D, 2.6D, 0D, 200D, "1 lubina limpia")
        add("calamares-romana", "Calamares a la romana", 220D, 11D, 18D, 11.5D, 0.7D, 150D, "1 ración")
        add("pulpo", "Pulpo cocido", 82D, 15D, 2.2D, 1D, 0D, 150D, "1 ración")
        add("boquerones-vinagre", "Boquerones en vinagre", 160D, 19D, 0D, 9D, 0D, 80D, "1 ración")
        add("mejillones", "Mejillones al vapor", 86D, 12D, 3.7D, 2.2D, 0D, 150D, "1 ración sin concha")
        add("langostinos", "Langostinos cocidos", 95D, 21D, 0D, 1.2D, 0D, 120D, "6 langostinos")
        add("salmon-ahumado", "Salmón ahumado", 180D, 22D, 0D, 10D, 0D, 50D, "3 lonchas")

        ' Lácteos y postres
        add("queso-manchego", "Queso manchego semicurado", 380D, 25D, 0.5D, 31D, 0D, 30D, "3 cuñas finas")
        add("queso-tierno", "Queso tierno", 330D, 22D, 1D, 27D, 0D, 30D, "2 lonchas")
        add("queso-lonchas", "Queso en lonchas (tipo sándwich)", 300D, 20D, 3D, 23D, 0D, 20D, "1 loncha")
        add("queso-cabra", "Rulo de queso de cabra", 300D, 18D, 1.5D, 25D, 0D, 30D, "1 rodaja")
        add("mozzarella", "Mozzarella", 250D, 18D, 2D, 19D, 0D, 125D, "1 bola")
        add("queso-rallado", "Queso rallado", 390D, 28D, 1D, 31D, 0D, 15D, "1 puñado")
        add("queso-untar", "Queso de untar", 230D, 6D, 4D, 21D, 0D, 20D, "1 porción")
        add("queso-batido", "Queso fresco batido 0 %", 46D, 8D, 3.5D, 0.2D, 0D, 125D, "media tarrina")
        add("yogur-desnatado", "Yogur natural desnatado", 38D, 4.3D, 5.4D, 0.1D, 0D, 125D, "1 yogur")
        add("yogur-azucarado", "Yogur de sabores", 90D, 3.2D, 14D, 2.3D, 0D, 125D, "1 yogur")
        add("yogur-proteico", "Yogur alto en proteínas", 60D, 10D, 4D, 0.2D, 0D, 200D, "1 tarrina")
        add("kefir", "Kéfir", 60D, 3.5D, 4.5D, 3D, 0D, 200D, "1 vaso")
        add("natillas", "Natillas", 125D, 3.3D, 19D, 3.8D, 0D, 125D, "1 natillas")
        add("flan", "Flan de huevo", 130D, 4D, 21D, 3.5D, 0D, 100D, "1 flan")
        add("arroz-leche", "Arroz con leche", 130D, 3.3D, 21D, 3.7D, 0.2D, 125D, "1 tarrina")
        add("cuajada", "Cuajada", 95D, 5D, 5D, 6D, 0D, 125D, "1 cuajada")
        add("helado", "Helado de vainilla", 207D, 3.5D, 24D, 11D, 0D, 70D, "1 bola")
        add("bebida-soja", "Bebida de soja", 40D, 3.3D, 2.5D, 1.8D, 0.5D, 250D, "1 vaso")
        add("bebida-almendras", "Bebida de almendras", 25D, 0.5D, 3D, 1.2D, 0.2D, 250D, "1 vaso")

        ' Platos preparados y de la nevera
        add("gazpacho", "Gazpacho", 45D, 0.8D, 4D, 2.8D, 0.8D, 250D, "1 vaso")
        add("salmorejo", "Salmorejo", 90D, 1.5D, 7D, 6.5D, 1D, 250D, "1 cuenco")
        add("ensaladilla-rusa", "Ensaladilla rusa", 160D, 3D, 9D, 12D, 1.5D, 150D, "1 ración")
        add("empanadilla", "Empanadilla de atún", 290D, 8D, 30D, 15D, 1.5D, 40D, "1 empanadilla")
        add("empanada-gallega", "Empanada gallega", 270D, 9D, 28D, 13D, 1.5D, 150D, "1 porción")
        add("lasana", "Lasaña de carne", 140D, 7.5D, 13D, 6.5D, 1D, 300D, "1 ración")
        add("canelones", "Canelones de carne", 150D, 7D, 14D, 7D, 1D, 250D, "1 ración")
        add("pizza-congelada", "Pizza congelada (jamón y queso)", 245D, 11D, 29D, 9D, 2D, 175D, "media pizza")
        add("croquetas-pollo", "Croquetas de pollo", 220D, 7D, 23D, 11D, 1D, 30D, "1 croqueta")
        add("cocido", "Cocido madrileño", 150D, 11D, 11D, 7D, 3.5D, 400D, "1 plato")
        add("fabada", "Fabada", 165D, 9D, 13D, 8.5D, 5D, 350D, "1 plato")
        add("lentejas-chorizo", "Lentejas con chorizo", 135D, 7.5D, 15D, 5D, 5D, 350D, "1 plato")
        add("arroz-cubana", "Arroz a la cubana", 165D, 5D, 23D, 6D, 1D, 350D, "1 plato")
        add("macarrones-tomate", "Macarrones con tomate y chorizo", 175D, 6.5D, 24D, 6D, 1.8D, 300D, "1 plato")
        add("sandwich-mixto", "Sándwich mixto", 280D, 14D, 28D, 12D, 2D, 120D, "1 sándwich")
        add("hummus-bote", "Hummus (tarrina)", 300D, 7D, 13D, 24D, 5D, 30D, "2 cucharadas")
        add("guacamole", "Guacamole", 155D, 1.8D, 6D, 14D, 4.5D, 30D, "2 cucharadas")

        ' Salsas y aceites
        add("mayonesa", "Mayonesa", 720D, 1.2D, 1.5D, 79D, 0D, 15D, "1 cucharada")
        add("mayonesa-ligera", "Mayonesa ligera", 290D, 0.8D, 7D, 29D, 0D, 15D, "1 cucharada")
        add("ketchup", "Kétchup", 110D, 1.2D, 25D, 0.2D, 0.5D, 15D, "1 cucharada")
        add("alioli", "Alioli", 750D, 1D, 2D, 82D, 0D, 15D, "1 cucharada")
        add("aceite-girasol", "Aceite de girasol", 884D, 0D, 0D, 100D, 0D, 10D, "1 cucharada")

        ' Picoteo y dulces
        add("patatas-chips", "Patatas fritas de bolsa", 535D, 6D, 52D, 33D, 4.5D, 30D, "1 puñado")
        add("nachos", "Nachos de maíz", 500D, 7D, 60D, 25D, 5D, 30D, "1 puñado")
        add("pipas", "Pipas de girasol (peladas)", 590D, 21D, 17D, 51D, 9D, 25D, "1 puñado")
        add("frutos-secos-mezcla", "Frutos secos variados", 600D, 18D, 18D, 51D, 7D, 30D, "1 puñado")
        add("pistachos", "Pistachos", 570D, 20D, 28D, 45D, 10D, 30D, "1 puñado")
        add("anacardos", "Anacardos", 580D, 18D, 30D, 44D, 3D, 30D, "1 puñado")
        add("chocolate-leche", "Chocolate con leche", 540D, 7D, 57D, 31D, 2D, 20D, "2 onzas")
        add("barrita-cereales", "Barrita de cereales", 400D, 6D, 68D, 11D, 4D, 25D, "1 barrita")
        add("barrita-proteina", "Barrita de proteínas", 370D, 30D, 35D, 12D, 6D, 50D, "1 barrita")
        add("turron-duro", "Turrón duro", 520D, 12D, 48D, 31D, 4D, 25D, "1 porción")
        add("turron-blando", "Turrón blando", 540D, 13D, 42D, 35D, 4D, 25D, "1 porción")
        add("polvoron", "Polvorón", 530D, 6D, 55D, 32D, 2D, 30D, "1 polvorón")
        add("membrillo", "Dulce de membrillo", 260D, 0.4D, 65D, 0.1D, 1.5D, 30D, "1 porción")

        ' Bebidas
        add("cerveza-sin", "Cerveza sin alcohol", 20D, 0.3D, 4.3D, 0D, 0D, 330D, "1 tercio")
        add("cerveza-cana", "Caña de cerveza", 43D, 0.5D, 3.6D, 0D, 0D, 200D, "1 caña")
        add("tinto-verano", "Tinto de verano", 50D, 0.1D, 6D, 0D, 0D, 250D, "1 vaso")
        add("vino-blanco", "Vino blanco", 82D, 0.1D, 2.6D, 0D, 0D, 150D, "1 copa")
        add("refresco-zero", "Refresco sin azúcar", 1D, 0D, 0D, 0D, 0D, 330D, "1 lata")
        add("refresco-naranja", "Refresco de naranja", 40D, 0D, 10D, 0D, 0D, 330D, "1 lata")
        add("bebida-isotonica", "Bebida isotónica", 25D, 0D, 6D, 0D, 0D, 500D, "1 botella")
        add("zumo-envasado", "Zumo envasado (naranja)", 43D, 0.6D, 9.8D, 0.1D, 0.2D, 200D, "1 vaso")
        add("horchata", "Horchata", 70D, 0.5D, 13D, 2D, 0.3D, 250D, "1 vaso")
        add("batido-cacao", "Batido de cacao", 75D, 3D, 11D, 1.8D, 0.5D, 200D, "1 brik")
        add("cafe-cortado", "Café cortado", 15D, 0.8D, 1.2D, 0.6D, 0D, 70D, "1 taza")
        add("cafe-capuchino", "Capuchino", 45D, 2.5D, 4D, 2D, 0D, 200D, "1 taza")

        ApplySugarSalt(list)
        Return list
    End Function

    ''' <summary>
    ''' Azúcares y sal por 100 g de cada alimento básico (0.114), valores medios aproximados (BEDCA / USDA;
    ''' la sal de embutidos, quesos, conservas y platos es la habitual de lo que se vende). Formato «clave:azúcares/sal».
    ''' </summary>
    Private Const SugarSalt As String =
        "manzana:10.4/0;platano:12.2/0;naranja:9.4/0;mandarina:10.6/0;pera:9.8/0;fresas:4.9/0;uvas:16/0;kiwi:9/0;sandia:6.2/0;melon:8/0.04;" &
        "pina:9.9/0;melocoton:8.4/0;arandanos:10/0;aguacate:0.7/0.02;datiles:63/0;tomate:2.6/0.01;lechuga:1.2/0.03;zanahoria:4.7/0.17;brocoli:1.4/0.1;calabacin:2.5/0.02;" &
        "espinacas:0.4/0.2;pimiento-rojo:4.2/0.01;cebolla:4.2/0.01;pepino:1.7/0.01;champinones:2/0.01;judias-verdes:1.6/0.01;patata-cocida:0.9/0.01;patatas-fritas:0.3/0.5;boniato:6.5/0.1;arroz-cocido:0.1/0;" &
        "arroz-crudo:0.1/0.01;arroz-integral-cocido:0.4/0.01;pasta-cocida:0.6/0;pasta-cruda:2.7/0.01;pan-blanco:2.5/1.3;pan-integral:4/1.2;pan-molde:5/1.1;avena:1/0.01;quinoa-cocida:0.9/0.02;cuscus-cocido:0.1/0.02;" &
        "tortita-maiz:0.8/0.6;lentejas-cocidas:1.8/0.01;garbanzos-cocidos:4.8/0.02;alubias-cocidas:0.3/0.01;hummus:0.3/1;pechuga-pollo:0/0.18;muslo-pollo:0/0.25;pavo:0/0.15;ternera:0/0.15;carne-picada:0/0.2;" &
        "lomo-cerdo:0/0.15;jamon-serrano:0.5/4.5;jamon-cocido:1/2;huevo:0.4/0.35;clara-huevo:0.7/0.42;tortilla-patata:1/0.8;salmon:0/0.15;merluza:0/0.25;atun-natural:0/0.9;atun-aceite:0/0.9;" &
        "gambas:0/1;sardinas:0/0.3;leche-entera:4.7/0.1;leche-semi:4.8/0.1;leche-desnatada:4.9/0.1;bebida-avena:4/0.1;yogur-natural:4.7/0.13;yogur-griego:4/0.1;skyr:3.5/0.1;queso-fresco:3/0.9;" &
        "queso-curado:0/1.8;requeson:3/0.6;aceite-oliva:0/0;mantequilla:0.6/0.1;almendras:4.4/0;nueces:2.6/0;cacahuetes:4/0.5;crema-cacahuete:6/0.4;chocolate-negro:24/0.02;miel:82/0;" &
        "azucar:100/0;proteina-suero:6/0.4;cafe-solo:0/0;cafe-con-leche:2.5/0.05;zumo-naranja:8.4/0;refresco-cola:10.6/0.01;cerveza:0.2/0.01;vino-tinto:0.6/0.01;pizza:3.5/1.3;hamburguesa:5/1.2;" &
        "croquetas:2/1.2;paella:0.8/0.8;ensalada-mixta:1.5/0.4;bocadillo-jamon:2/2.2;galletas-maria:22/0.6;croissant:11/1;cerezas:12.8/0;mango:13.7/0;ciruela:9.9/0;higos:16/0;" &
        "granada:13.7/0;frambuesas:4.4/0;nectarina:7.9/0;caqui:12.5/0;pimiento-verde:2.4/0.01;berenjena:3.5/0.01;coliflor:1.9/0.04;alcachofa:1/0.2;esparragos-trigueros:1.9/0.01;esparragos-bote:1.5/0.9;" &
        "guisantes:5.9/0.01;maiz-dulce:4.5/0.6;ensalada-bolsa:1.5/0.05;tomate-frito:8/1.2;pisto:4/0.8;aceitunas:0/4;pepinillos:2/2.5;pan-pueblo:1.5/1.3;pan-molde-integral:5/1.1;picos:2/1.8;" &
        "pan-tostado:5/1.4;tortilla-trigo:3/1.2;arroz-basmati-cocido:0.1/0;fideos-cocidos:0.6/0;gnocchi:1/1;cereales-maiz:8/1.1;cereales-chocolate:25/0.5;muesli:20/0.1;granola:20/0.3;magdalenas:30/0.7;" &
        "donut:22/0.8;palmera-chocolate:28/0.6;ensaimada:18/0.6;churros:2/0.8;galletas-digestive:17/1.2;galletas-chocolate:35/0.6;bizcocho:28/0.5;cacao-soluble:75/0.1;mermelada:55/0.05;crema-cacao:57/0.1;" &
        "lentejas-bote:1/0.6;garbanzos-bote:1/0.6;alubias-bote:1/0.6;caballa-aceite:0/1;sardinillas-aceite:0/1;mejillones-escabeche:1/1.5;berberechos:0/1.5;bonito-aceite:0/1;surimi:6/1.8;gulas:2/2;" &
        "pechuga-pavo-fiambre:1.5/1.8;chorizo:1/4;salchichon:1/4;fuet:1/4.5;lomo-embuchado:0.5/4.2;jamon-iberico:0.5/4.2;mortadela:1/2.2;bacon:0.5/2.5;salchichas-frankfurt:1/2;salchichas-frescas:0.5/1.6;" &
        "hamburguesa-vacuno:0.5/1.2;hamburguesa-pollo:1/1.2;albondigas:2/1.1;secreto-iberico:0/0.2;chuleta-cerdo:0/0.15;cordero:0/0.2;conejo:0.5/0.6;pollo-asado:0/0.6;nuggets:1/1.3;san-jacobo:1.5/1.6;" &
        "bacalao:0/0.5;dorada:0/0.25;lubina:0/0.2;calamares-romana:1/0.9;pulpo:0/0.6;boquerones-vinagre:0/2;mejillones:0/0.9;langostinos:0/1.3;salmon-ahumado:0/3;queso-manchego:0.5/1.8;" &
        "queso-tierno:0.5/1.5;queso-lonchas:4/2.3;queso-cabra:1/1.4;mozzarella:1/0.5;queso-rallado:0.5/2;queso-untar:4/0.8;queso-batido:4/0.1;yogur-desnatado:5/0.13;yogur-azucarado:13/0.13;yogur-proteico:4/0.12;" &
        "kefir:4/0.1;natillas:15/0.2;flan:20/0.2;arroz-leche:13/0.1;cuajada:4.5/0.1;helado:21/0.2;bebida-soja:2.5/0.1;bebida-almendras:3/0.1;gazpacho:2.5/0.8;salmorejo:3/0.8;" &
        "ensaladilla-rusa:1.5/0.8;empanadilla:2/1;empanada-gallega:2.5/1;lasana:3/0.9;canelones:3/0.9;pizza-congelada:3/1.3;croquetas-pollo:2/1.1;cocido:0.8/0.9;fabada:0.5/1.2;lentejas-chorizo:1.2/0.9;" &
        "arroz-cubana:3/0.5;macarrones-tomate:3/0.8;sandwich-mixto:3/1.8;hummus-bote:0.5/1;guacamole:1.5/0.8;mayonesa:1.5/1.4;mayonesa-ligera:4/1.5;ketchup:22/1.8;alioli:0.5/1.2;aceite-girasol:0/0;" &
        "patatas-chips:0.5/1.3;nachos:1.5/1.2;pipas:2.6/1.2;frutos-secos-mezcla:4/0.3;pistachos:7.7/0.3;anacardos:6/0.1;chocolate-leche:52/0.2;barrita-cereales:28/0.4;barrita-proteina:6/0.5;turron-duro:40/0.1;" &
        "turron-blando:40/0.1;polvoron:30/0.2;membrillo:60/0.02;cerveza-sin:3/0.01;cerveza-cana:0.2/0.01;tinto-verano:6/0.01;vino-blanco:1/0.01;refresco-zero:0/0.02;refresco-naranja:10/0.02;bebida-isotonica:6/0.3;" &
        "zumo-envasado:9/0.02;horchata:12/0.05;batido-cacao:10.5/0.15;cafe-cortado:1.2/0.03;cafe-capuchino:4/0.1"

    Private Shared Sub ApplySugarSalt(list As List(Of FoodProduct))
        Dim byKey = list.ToDictionary(Function(f) f.SourceKey, StringComparer.OrdinalIgnoreCase)
        For Each item In SugarSalt.Split(";"c)
            Dim parts = item.Split(":"c)
            Dim values = parts(1).Split("/"c)
            Dim food As FoodProduct = Nothing
            If byKey.TryGetValue(parts(0), food) Then
                food.Sugar = Decimal.Parse(values(0), CultureInfo.InvariantCulture)
                food.Salt = Decimal.Parse(values(1), CultureInfo.InvariantCulture)
            End If
        Next
    End Sub

End Class

''' <summary>Normalización de textos de búsqueda (sin tildes, minúsculas, palabras).</summary>
Public NotInheritable Class FoodText

    Private Sub New()
    End Sub

    Public Shared Function Normalize(value As String) As String
        If String.IsNullOrEmpty(value) Then Return ""
        Dim decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD)
        Dim builder As New StringBuilder(decomposed.Length)
        For Each c In decomposed
            If CharUnicodeInfo.GetUnicodeCategory(c) <> UnicodeCategory.NonSpacingMark Then builder.Append(c)
        Next
        Return builder.ToString().Normalize(NormalizationForm.FormC)
    End Function

    Public Shared Function Words(query As String) As List(Of String)
        Return Normalize(If(query, "")).Split(New Char() {" "c, ","c, "."c, "-"c, "/"c}, StringSplitOptions.RemoveEmptyEntries) _
            .Where(Function(w) w.Length >= 2).Distinct().Take(6).ToList()
    End Function

End Class

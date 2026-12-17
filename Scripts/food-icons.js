/*
 * MA'S FOOD TRUCKER: iconos minimalistas de alimentos (SVG de trazo, 24 × 24, color del texto).
 * Se usan en la lista de alimentos cuando el producto no tiene logotipo de supermercado o marca:
 * window.ftFoodIcon(nombre) devuelve el SVG del tipo de alimento que encaja con el nombre (o uno genérico).
 * Las reglas van en orden: las más concretas primero («chocolate con leche» antes que «leche»).
 */
(function () {
    "use strict";

    var ICONS = {
        shaker: '<path d="M7 8h10l-1.2 13H8.2z"/><path d="M8 3h8v5H8z"/><path d="M7.6 13h8.8"/>',
        yogurt: '<path d="M5 8h14l-1.8 12H6.8z"/><path d="M4 8h16"/><path d="M8.5 4.5h7L16 8H8z"/>',
        icecream: '<path d="M8 11.5 12 21l4-9.5"/><path d="M7 11.5a5 5 0 0 1 10 0z"/>',
        milk: '<path d="M8 3h8v3l2.5 3.5V21h-13V9.5L8 6z"/><path d="M5.5 9.5h13"/><path d="M9.5 14h5"/>',
        cheese: '<path d="M3 18.5V12L15 5l6 5v8.5z"/><path d="M3 12h18"/><path d="M8 15.5h.01M15 15h.01M12 13.5h.01"/>',
        egg: '<path d="M12 3c3.6 0 6.5 5.6 6.5 10.2a6.5 6.5 0 0 1-13 0C5.5 8.6 8.4 3 12 3z"/>',
        coffee: '<path d="M4 9h13v4.5a6.5 6.5 0 0 1-6.5 6.5h0A6.5 6.5 0 0 1 4 13.5z"/><path d="M17 11h1.5a2.5 2.5 0 0 1 0 5H16"/><path d="M8.5 3.5v2.5M12.5 3.5v2.5"/>',
        chocolate: '<rect x="6" y="3" width="12" height="18" rx="2"/><path d="M6 9h12M6 15h12M12 3v18"/>',
        cookie: '<circle cx="12" cy="12" r="8.5"/><path d="M9 9h.01M15 9.5h.01M9.5 15h.01M14.5 14.5h.01M12 12h.01"/>',
        pastry: '<path d="M5 12h14l-2 8H7z"/><path d="M5 12a3 3 0 0 1 2.2-5A5 5 0 0 1 16.8 7 3 3 0 0 1 19 12"/>',
        pizza: '<path d="M12 21 3.5 6.5c5.5-3.3 11.5-3.3 17 0z"/><path d="M5 9c4.6-2.4 9.4-2.4 14 0"/><path d="M10 12h.01M14 12.5h.01M12 16.5h.01"/>',
        burger: '<path d="M4 11a8 6 0 0 1 16 0z"/><path d="M3 14.5h18"/><path d="M4 17.5h16a2.5 2.5 0 0 1-2.5 2.5h-11A2.5 2.5 0 0 1 4 17.5z"/>',
        sandwich: '<path d="M3 13 12 5l9 8z"/><path d="M3 13v3h18v-3"/><path d="M5 19h14"/>',
        bread: '<path d="M6 20v-9.3A3.8 3.8 0 0 1 8 3.5h8a3.8 3.8 0 0 1 2 7.2V20z"/>',
        bowl: '<path d="M3 11h18a9 9 0 0 1-18 0z"/><path d="M8.5 21h7"/><path d="M8 7.5h.01M12 6.5h.01M16 7.5h.01"/>',
        pasta: '<path d="M3 12h18a9 9 0 0 1-18 0z"/><path d="M8.5 21h7"/><path d="M7 9c1.5-3.5 2.5 1 4-3s2.5 1 4-3"/>',
        soup: '<path d="M3 11h18a9 9 0 0 1-18 0z"/><path d="M8.5 21h7"/><path d="M9 7.5c0-1.5 1-2 1-3.5M14 7.5c0-1.5 1-2 1-3.5"/>',
        beans: '<ellipse cx="8.5" cy="12" rx="3.6" ry="6.2" transform="rotate(-18 8.5 12)"/><ellipse cx="15.5" cy="12" rx="3.6" ry="6.2" transform="rotate(18 15.5 12)"/>',
        fish: '<path d="M2.5 12c3.4-5.2 9.6-6 13.6-1.8L21 7v10l-4.9-3.2C12.1 18 5.9 17.2 2.5 12z"/><path d="M7.5 11h.01"/>',
        seafood: '<path d="M7 6.5c6-2.5 12.5 1.5 11.5 7.5s-7.5 7-10.5 4l3-2"/><path d="M7 6.5C5 7.5 4 9.5 5 12"/><path d="M12 9.5l-1.5 3M15.5 11l-2.5 2"/>',
        chicken: '<path d="M15.5 3.5a5 5 0 0 1 3.6 8.5c-2 2-4.9 2.1-6.1 1.1l-3.6 3.6a2.2 2.2 0 1 1-2.9 1 2.2 2.2 0 1 1 .9-3l3.6-3.6c-1-1.2-.9-4.1 1.1-6.1a5 5 0 0 1 3.4-1.5z"/>',
        sausage: '<path d="M5.5 17.5c-2-2-1.5-4.5 1-6.5l6-5c2.5-2 5-2 6.5-.5s1.5 4-.5 6.5l-5 6c-2 2.5-4.5 3-6.5 1z"/><path d="M9.5 11l2 2M13 8l2 2"/>',
        meat: '<path d="M4.5 10C6.5 4.5 15 3.5 18.5 7.5s1.5 11.5-5 12.5S2.5 15.5 4.5 10z"/><circle cx="14" cy="11.5" r="2.2"/>',
        chips: '<path d="M6 3h12l-1 3 1 12-1 3H7l-1-3 1-12z"/><path d="M9 11c1.2 1.2 4.8 1.2 6 0"/>',
        potato: '<path d="M6 7.5c3-4.5 11.5-4.5 13.5.5s-1.5 11.5-7.5 12S3 12 6 7.5z"/><path d="M10 10h.01M14.5 12.5h.01M10.5 15.5h.01"/>',
        jar: '<rect x="6" y="8" width="12" height="13" rx="2.5"/><path d="M7.5 3.5h9V8h-9z"/><path d="M9 13h6"/>',
        oil: '<path d="M12 3c3.2 4.2 6 7.6 6 11.2a6 6 0 0 1-12 0C6 10.6 8.8 7.2 12 3z"/>',
        nut: '<path d="M12 3.5c4 0 6.5 3.3 6.5 7.5S15.2 20.5 12 20.5 5.5 15.2 5.5 11 8 3.5 12 3.5z"/><path d="M12 6.5v11"/>',
        banana: '<path d="M4 13.5c3 5.5 11.5 6.5 15.5-.5 1.1-2 1.2-5 .2-7.5l-1.4.6c.2 6.4-6.5 9.6-12.8 6.4z"/>',
        citrus: '<circle cx="12" cy="12" r="8.5"/><circle cx="12" cy="12" r="5.5"/><path d="M12 6.5v11M6.5 12h11M8.1 8.1l7.8 7.8M15.9 8.1l-7.8 7.8"/>',
        berry: '<path d="M12 8.5c4 0 7 1.6 7 5 0 4-4 7.5-7 7.5s-7-3.5-7-7.5c0-3.4 3-5 7-5z"/><path d="M8.5 4.5 12 8.5l3.5-4M12 3.5v5"/><path d="M10 13h.01M14 13h.01M12 16h.01"/>',
        fruit: '<path d="M12 7.5c-1.6-1.1-5.2-1.6-6.6 1.6S5 16.5 7 19.2s3.6 2 5 1.1c1.4.9 3 1.6 5-1.1s3-7 1.6-10.1S13.6 6.4 12 7.5z"/><path d="M12 7.5c0-2 1-3.6 3-4.2"/>',
        leaf: '<path d="M5 19C5 10.5 10 5 20 4c-1 10-6.5 15-15 15z"/><path d="M5 19l8.5-8.5"/>',
        tomato: '<circle cx="12" cy="13.5" r="7"/><path d="M8.8 6.8 12 8.3l3.2-1.5M12 8.3V4"/>',
        carrot: '<path d="M15.5 8.5 5 19.5c-.8.8.2 1.8 1 1l11-10.5z"/><path d="M15.5 8.5c1-2 1-4 0-5.5M17.5 10.5c2-1 4-1 5.5 0M16 8c1.5-1.5 3.5-2.5 5-2.5"/>',
        beer: '<path d="M6 8h10v11a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2z"/><path d="M16 10.5h2a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2h-2"/><path d="M6 8a2.5 2.5 0 0 1 3-3.2 3 3 0 0 1 5 0A2.5 2.5 0 0 1 16 8"/>',
        wine: '<path d="M8 3h8c0 5.5-1.2 8.5-4 8.5S8 8.5 8 3z"/><path d="M12 11.5V20M8.5 20.5h7"/>',
        can: '<rect x="7" y="3" width="10" height="18" rx="2.5"/><path d="M7 7h10M7 17h10"/>',
        glass: '<path d="M6 4h12l-1.6 16.5H7.6z"/><path d="M6.6 10h10.8"/><path d="M14 2.5 13 10"/>',
        plate: '<circle cx="12" cy="12.5" r="6"/><circle cx="12" cy="12.5" r="3"/><path d="M2.5 4v4.5a1.5 1.5 0 0 0 3 0V4M4 9v11M21.5 4c-1.4 0-2.2 2-2.2 5s.8 3 2.2 3v8"/>'
    };

    // Palabras sin tildes, en minúsculas; cada regla, de más concreta a más general.
    var RULES = [
        ["shaker", /\b(proteina|proteinas|whey|isolate|creatina)\b/],
        ["chocolate", /\b(chocolate|cacao|nocilla|nutella|bombon\w*|turron\w*)\b/],
        ["coffee", /\b(cafe|capuchino|cappuccino|cortado|espresso|latte|infusion|te verde|te negro|manzanilla|cola cao|colacao)\b/],
        ["yogurt", /\b(yogur\w*|yoghurt|skyr|kefir|cuajada|natillas?|flan\w*|bifidus|actimel|danonino|petit|postre lacteo|arroz con leche)\b/],
        ["icecream", /\b(helado\w*|polo|sorbete|granizado)\b/],
        ["cheese", /\b(queso\w*|mozzarella|requeson|burrata|parmesano|emmental|gouda|brie|camembert|feta|ricotta|mascarpone)\b/],
        ["egg", /\b(huevo\w*|clara de huevo|tortilla de patatas?|tortilla francesa|revuelto)\b/],
        ["cookie", /\b(galleta\w*|cookie\w*|polvoron\w*|digestive|tortas? de aceite)\b/],
        ["pastry", /\b(magdalena\w*|bollo\w*|bolleria|croissant|cruasan\w*|donut\w*|palmera\w*|ensaimada\w*|bizcocho\w*|tarta\w*|churro\w*|porra\w*|muffin\w*|brownie\w*|napolitana\w*|berlina\w*|gofre\w*|tortita\w* americana)\b/],
        ["pizza", /\b(pizza\w*)\b/],
        ["burger", /\b(hamburguesa\w*|burger\w*)\b/],
        ["sandwich", /\b(bocadillo\w*|sandwich\w*|montadito\w*|empanad\w*|kebab|taco\w*|burrito\w*|wrap)\b/],
        ["chips", /\b(chips|patatas? fritas de bolsa|nachos|palomitas|snack\w*|gusanitos|ganchitos|doritos|pringles)\b/],
        ["milk", /\b(bebida\w* (vegetal )?de (avena|soja|almendras?|arroz|coco|avellanas?|anacardos?)|leche condensada|leche evaporada)\b/],
        ["soup", /\b(sopa\w*|crema de (verduras?|calabaza|calabacin|champinon\w*|marisco|zanahoria|puerros?|espinacas?|guisantes|setas|tomate|brocoli)|gazpacho|salmorejo|caldo\w*|pure\w*|cocido (madrileno|montanes|gallego)|fabada|guiso\w*|potaje\w*|consome)\b/],
        ["pasta", /\b(pasta\w*|espagueti\w*|spaghetti|macarron\w*|fideo\w*|tallarin\w*|lasana\w*|canelon\w*|noqui\w*|gnocchi|ravioli\w*|tortellini|penne|fusilli)\b/],
        ["bowl", /\b(arroz|paella|risotto|quinoa|cuscus|bulgur|cereal\w*|avena|muesli|granola|copos|corn flakes)\b/],
        ["bread", /\b(pan|panes|panecillo\w*|tostada\w*|biscote\w*|picos|regan\w*|baguette|chapata|tortilla de trigo|tortillas de trigo|tortitas? de (maiz|arroz)|molde)\b/],
        ["beans", /\b(lenteja\w*|garbanzo\w*|alubia\w*|judia\w* blanca\w*|habas?|hummus|edamame|soja texturizada|legumbre\w*)\b/],
        ["seafood", /\b(gamba\w*|langostino\w*|mejillon\w*|berberecho\w*|calamar\w*|pulpo|sepia|almeja\w*|marisco\w*|navaja\w*|cigala\w*|chipiron\w*)\b/],
        ["fish", /\b(pescado\w*|atun|bonito|salmon|merluza|bacalao|sardin\w*|caballa|dorada|lubina|anchoa\w*|boqueron\w*|gula\w*|surimi|trucha|rape|lenguado|emperador|melva)\b/],
        ["chicken", /\b(pollo|pavo|nugget\w*|alita\w*|muslo\w*|contramuslo\w*)\b/],
        ["sausage", /\b(jamon|chorizo|salchichon|fuet|lomo embuchado|mortadela|salami|bacon|beicon|panceta|salchicha\w*|embutido\w*|fiambre|sobrasada|morcilla|longaniza|butifarra|cecina)\b/],
        ["meat", /\b(ternera|cerdo|carne\w*|lomo|cordero|conejo|filete\w*|chuleta\w*|chuletilla\w*|secreto|solomillo|albondiga\w*|costilla\w*|san jacobo|vacuno|buey|entrecot|pluma|presa|magro)\b/],
        ["jar", /\b(salsa\w*|ketchup|mayonesa|alioli|mostaza|tomate frito|mermelada|confitura|miel|membrillo|azucar|sirope|pisto|pesto)\b/],
        ["oil", /\b(aceite\w*|mantequilla|margarina|manteca)\b/],
        ["nut", /\b(almendra\w*|nuez|nueces|cacahuete\w*|anacardo\w*|pistacho\w*|avellana\w*|pipas|frutos secos|crema de cacahuete|semillas?|chia|sesamo)\b/],
        ["beer", /\b(cerveza\w*|cana|tercio|lager|ipa|radler)\b/],
        ["wine", /\b(vino\w*|tinto|sangria|cava|champan|vermut|sidra)\b/],
        ["can", /\b(refresco\w*|cola|fanta|sprite|aquarius|isotonica|energetica|tonica|gaseosa|soda|pepsi|red bull|monster)\b/],
        ["glass", /\b(zumo\w*|agua|smoothie|horchata|limonada|bebida\w*|nectar|batido\w*|licuado)\b/],
        ["milk", /\b(leche\w*)\b/],
        ["potato", /\b(patata\w*|boniato\w*|batata\w*|yuca)\b/],
        ["tomato", /\b(tomate\w*)\b/],
        ["carrot", /\b(zanahoria\w*)\b/],
        ["banana", /\b(platano\w*|banana\w*)\b/],
        ["citrus", /\b(naranja\w*|mandarina\w*|limon\w*|lima|pomelo\w*|clementina\w*)\b/],
        ["berry", /\b(fresa\w*|freson\w*|frambuesa\w*|arandano\w*|cereza\w*|mora\w*|uva\w*|grosella\w*)\b/],
        ["fruit", /\b(manzana\w*|pera|peras|melocoton\w*|kiwi\w*|pina|mango\w*|melon\w*|sandia\w*|ciruela\w*|higo\w*|granada\w*|nectarina\w*|caqui\w*|datil\w*|fruta\w*|albaricoque\w*|aguacate\w*|papaya|coco|macedonia|compota)\b/],
        ["leaf", /\b(lechuga\w*|ensalada\w*|ensaladilla\w*|espinaca\w*|brocoli|verdura\w*|acelga\w*|col|coliflor|calabacin\w*|pepino\w*|pimiento\w*|cebolla\w*|judia\w* verde\w*|champinon\w*|seta\w*|esparrago\w*|alcachofa\w*|berenjena\w*|guisante\w*|maiz|aceituna\w*|pepinillo\w*|puerro\w*|ajo|calabaza|rucula|canonigo\w*|kale|apio|remolacha|hortaliza\w*|menestra|wok)\b/]
    ];

    function normalize(text) {
        return String(text || "").toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/[^a-z0-9%]+/g, " ").trim();
    }

    function kindOf(name) {
        var text = " " + normalize(name) + " ";
        for (var i = 0; i < RULES.length; i += 1) {
            if (RULES[i][1].test(text)) { return RULES[i][0]; }
        }
        return "plate";
    }

    window.ftFoodIcon = function (name) {
        return '<svg class="ft-food-icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false">' + ICONS[kindOf(name)] + "</svg>";
    };
    window.ftFoodIconKind = kindOf;
})();

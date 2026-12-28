''' <summary>Catálogo inicial de ejercicios funcionales. Se inserta de forma idempotente al arrancar la aplicación.</summary>
Public NotInheritable Class SeedExercises

    Public Shared Function All() As List(Of ExerciseCatalogItem)
        Dim items As New List(Of ExerciseCatalogItem)

        ' ----------------------------- CALENTAMIENTO -----------------------------
        items.Add(Ex("Movilidad articular general", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 45, 5, True, False,
            "Círculos suaves de tobillo, rodilla, cadera, hombro y cuello. Busca rango sin dolor."))
        items.Add(Ex("Marcha en el sitio", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 45, 5, True, False,
            "Eleva las rodillas de forma progresiva y acompaña con los brazos."))
        items.Add(Ex("Salto de tijera", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Saltos suaves abriendo brazos y piernas. Aterriza con las rodillas blandas."))
        items.Add(Ex("Skipping suave", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Rodillas altas a ritmo cómodo, pisando con la parte media del pie."))
        items.Add(Ex("Talones al glúteo", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Alterna talones hacia los glúteos manteniendo el torso erguido."))
        items.Add(Ex("Rodillas al pecho", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Sube una rodilla al pecho y alterna. Mantén el abdomen activo."))
        items.Add(Ex("Rotaciones de cadera", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Dibuja círculos amplios con la cadera, primero en un sentido y luego en el otro."))
        items.Add(Ex("Círculos de brazos", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Círculos pequeños que crecen progresivamente. Invierte el sentido a mitad."))
        items.Add(Ex("Gato-camello", "Calentamiento", "Calentamiento", 0, "reps", 1, 8, Nothing, 5, True, False,
            "En cuadrupedia alterna redondeo y extensión de la columna con control."))
        items.Add(Ex("Puente de glúteo", "Calentamiento", "Calentamiento", 0, "reps", 1, 12, Nothing, 5, True, False,
            "Tumbado, empuja con los talones y eleva la cadera sin arquear la lumbar."))
        items.Add(Ex("Sentadilla al aire", "Calentamiento", "Calentamiento", 0, "reps", 1, 10, Nothing, 5, True, False,
            "Sentadilla cómoda con pecho alto, rodillas alineadas con los pies."))
        items.Add(Ex("Zancada con rotación", "Calentamiento", "Calentamiento", 0, "reps", 1, 8, Nothing, 5, True, False,
            "Da un paso, baja la rodilla y rota el torso hacia la pierna delantera."))
        items.Add(Ex("Movilidad de tobillo", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Rodilla hacia la pared manteniendo el talón apoyado. Alterna los pies."))
        items.Add(Ex("Activación escapular", "Calentamiento", "Calentamiento", 0, "reps", 1, 10, Nothing, 5, True, False,
            "Junta y baja los omóplatos, como si quisieras guardarlos en los bolsillos traseros."))
        items.Add(Ex("Comba suave", "Calentamiento", "Calentamiento", EquipmentInfo.Comba, "time", 1, Nothing, 60, 5, True, False,
            "Saltos bajos y continuos. Relaja hombros y muñecas."))
        items.Add(Ex("Movilidad de hombro con barra", "Calentamiento", "Calentamiento", EquipmentInfo.Barra, "reps", 1, 8, Nothing, 5, True, False,
            "Con una barra ligera, pasa de delante a detrás con control y sin forzar."))
        items.Add(Ex("Balanceo de pierna", "Calentamiento", "Calentamiento", 0, "time", 1, Nothing, 40, 5, True, False,
            "Balanceos frontales y laterales de pierna, suaves y progresivos. Cambia de lado."))
        items.Add(Ex("Sentadilla con salto suave", "Calentamiento", "Calentamiento", 0, "reps", 1, 8, Nothing, 5, True, False,
            "Saltos pequeños y silenciosos, aterrizando con las rodillas alineadas."))

        ' ------------------------------- FUERZA: PIERNA -------------------------------
        items.Add(Ex("Sentadilla goblet", "Fuerza", "Tren inferior", EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 75, False, False,
            "Sujeta una mancuerna al pecho y baja manteniendo el torso erguido."))
        items.Add(Ex("Zancadas con mancuernas", "Fuerza", "Tren inferior", EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 75, False, False,
            "Paso largo, rodilla trasera cerca del suelo y empuja con la pierna delantera."))
        items.Add(Ex("Peso muerto rumano con mancuernas", "Fuerza", "Tren inferior", EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 75, False, False,
            "Lleva la cadera atrás con la espalda neutra y siente el estiramiento de isquios."))
        items.Add(Ex("Sentadilla búlgara", "Fuerza", "Tren inferior", EquipmentInfo.Mancuernas Or EquipmentInfo.Banca, "reps", 3, 8, Nothing, 80, False, False,
            "Pie trasero apoyado en la banca. Baja controlando la rodilla delantera."))
        items.Add(Ex("Step-up al cajón", "Fuerza", "Tren inferior", EquipmentInfo.Cajon, "reps", 3, 10, Nothing, 70, False, False,
            "Sube al cajón empujando con la pierna de apoyo. Baja con control y alterna."))
        items.Add(Ex("Sentadilla trasera con barra", "Fuerza", "Tren inferior", EquipmentInfo.Barra, "reps", 3, 8, Nothing, 90, False, False,
            "Barra sobre la espalda alta. Baja profundo manteniendo el core firme."))
        items.Add(Ex("Peso muerto con barra", "Fuerza", "Tren inferior", EquipmentInfo.Barra, "reps", 3, 8, Nothing, 90, False, False,
            "Empuja el suelo con los pies y mantén la barra pegada al cuerpo."))
        items.Add(Ex("Hip thrust en banca", "Fuerza", "Tren inferior", EquipmentInfo.Banca Or EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 70, False, False,
            "Espalda alta apoyada en la banca. Empuja la cadera arriba y aprieta glúteos."))
        items.Add(Ex("Puente de glúteo", "Fuerza", "Tren inferior", 0, "reps", 3, 15, Nothing, 50, False, False,
            "Tumbado, eleva la cadera y mantén dos segundos arriba en cada repetición."))
        items.Add(Ex("Sentadilla al aire", "Fuerza", "Tren inferior", 0, "reps", 3, 20, Nothing, 50, False, False,
            "Sentadilla completa con peso corporal. Controla el descenso y sube con intención."))
        items.Add(Ex("Zancada alterna", "Fuerza", "Tren inferior", 0, "reps", 3, 12, Nothing, 60, False, False,
            "Alterna piernas manteniendo el torso vertical y el paso estable."))
        items.Add(Ex("Elevación de talones", "Fuerza", "Tren inferior", 0, "reps", 3, 20, Nothing, 45, False, False,
            "Sube sobre la punta de los pies, pausa arriba y baja lento."))
        items.Add(Ex("Salto al cajón", "Fuerza", "Tren inferior", EquipmentInfo.Cajon, "reps", 3, 8, Nothing, 80, False, False,
            "Salta con ambos pies, aterriza suave y baja dando un paso. Prioriza técnica."))
        items.Add(Ex("Sentadilla con salto", "Fuerza", "Tren inferior", 0, "reps", 3, 10, Nothing, 70, False, False,
            "Salta desde la sentadilla y aterriza con las rodillas alineadas."))
        items.Add(Ex("Buenos días con barra", "Fuerza", "Tren inferior", EquipmentInfo.Barra, "reps", 3, 10, Nothing, 70, False, False,
            "Barra en espalda alta. Lleva la cadera atrás manteniendo la espalda neutra."))
        items.Add(Ex("Curl femoral con mancuerna", "Fuerza", "Tren inferior", EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 60, False, False,
            "Tumbado, sujeta la mancuerna entre los pies y flexiona las rodillas."))
        items.Add(Ex("Peso muerto a una pierna", "Fuerza", "Tren inferior", 0, "reps", 3, 8, Nothing, 45, False, False,
            "Equilibrio sobre una pierna, bisagra de cadera y vuelve. Alterna lados."))
        items.Add(Ex("Sentadilla sumo con mancuerna", "Fuerza", "Tren inferior", EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 70, False, False,
            "Pies anchos y punteras abiertas. Baja con la mancuerna entre las piernas."))

        ' ------------------------------- FUERZA: TREN SUPERIOR -------------------------
        items.Add(Ex("Press banca con barra", "Fuerza", "Tren superior", EquipmentInfo.Banca Or EquipmentInfo.Barra, "reps", 3, 8, Nothing, 90, False, False,
            "Baja la barra al pecho con control y empuja sin perder la posición de escápulas."))
        items.Add(Ex("Press banca con mancuernas", "Fuerza", "Tren superior", EquipmentInfo.Banca Or EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 80, False, False,
            "Codos a unos 45 grados. Empuja hacia arriba y controla la bajada."))
        items.Add(Ex("Flexiones", "Fuerza", "Tren superior", 0, "reps", 3, 12, Nothing, 60, False, False,
            "Cuerpo en línea recta, manos algo más anchas que los hombros."))
        items.Add(Ex("Flexiones inclinadas en banca", "Fuerza", "Tren superior", EquipmentInfo.Banca, "reps", 3, 12, Nothing, 55, False, False,
            "Manos en la banca. Cuanto más alta, más fácil. Mantén el core activo."))
        items.Add(Ex("Press militar con mancuernas", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 70, False, False,
            "Empuja las mancuernas sobre la cabeza sin arquear la lumbar."))
        items.Add(Ex("Press militar con barra", "Fuerza", "Tren superior", EquipmentInfo.Barra, "reps", 3, 8, Nothing, 80, False, False,
            "Barra a la altura de la barbilla y empuje vertical. Aprieta glúteos y abdomen."))
        items.Add(Ex("Fondos en banca", "Fuerza", "Tren superior", EquipmentInfo.Banca, "reps", 3, 10, Nothing, 65, False, False,
            "Manos en el borde de la banca. Baja los codos hacia atrás sin encoger hombros."))
        items.Add(Ex("Aperturas con mancuernas en banca", "Fuerza", "Tren superior", EquipmentInfo.Banca Or EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 65, False, False,
            "Abre los brazos con una ligera flexión de codo y vuelve sin chocar las mancuernas."))
        items.Add(Ex("Elevaciones laterales", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 15, Nothing, 50, False, False,
            "Sube los brazos hasta la altura de los hombros, sin balanceo."))
        items.Add(Ex("Push press con mancuernas", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 8, Nothing, 75, False, False,
            "Pequeña flexión de rodillas y empuje explosivo sobre la cabeza."))
        items.Add(Ex("Flexiones declinadas en cajón", "Fuerza", "Tren superior", EquipmentInfo.Cajon, "reps", 3, 10, Nothing, 65, False, False,
            "Pies sobre el cajón, manos en el suelo. Mantén la línea del cuerpo."))
        items.Add(Ex("Shoulder taps", "Fuerza", "Tren superior", 0, "reps", 3, 20, Nothing, 50, False, False,
            "En plancha alta, toca un hombro con la mano contraria sin mover la cadera."))
        items.Add(Ex("Remo con mancuerna", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 70, False, False,
            "Apoya una mano y lleva la mancuerna hacia la cadera con el codo pegado."))
        items.Add(Ex("Remo con barra", "Fuerza", "Tren superior", EquipmentInfo.Barra, "reps", 3, 8, Nothing, 80, False, False,
            "Bisagra de cadera y tira de la barra hacia el abdomen. No redondees la espalda."))
        items.Add(Ex("Remo invertido en barra", "Fuerza", "Tren superior", EquipmentInfo.Barra, "reps", 3, 8, Nothing, 75, False, False,
            "Barra baja y segura. Tira del pecho hacia la barra manteniendo el cuerpo recto."))
        items.Add(Ex("Curl de bíceps con mancuernas", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 50, False, False,
            "Codos fijos al torso. Sube y baja sin impulso."))
        items.Add(Ex("Curl martillo", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 50, False, False,
            "Agarre neutro, como si sujetaras un martillo. Controla la bajada."))
        items.Add(Ex("Remo al mentón con barra", "Fuerza", "Tren superior", EquipmentInfo.Barra, "reps", 3, 10, Nothing, 60, False, False,
            "Tira de la barra hacia el pecho con los codos altos, sin subir los hombros."))
        items.Add(Ex("Pájaro con mancuernas", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 12, Nothing, 55, False, False,
            "Torso inclinado, abre los brazos y aprieta la espalda alta."))
        items.Add(Ex("Superman", "Fuerza", "Tren superior", 0, "reps", 3, 15, Nothing, 45, False, False,
            "Tumbado boca abajo, eleva brazos y piernas sin forzar la lumbar."))
        items.Add(Ex("Flexiones diamante", "Fuerza", "Tren superior", 0, "reps", 3, 10, Nothing, 60, False, False,
            "Manos juntas formando un diamante. Codos cerca del torso."))
        items.Add(Ex("Pike push-up", "Fuerza", "Tren superior", 0, "reps", 3, 10, Nothing, 60, False, False,
            "Cadera arriba en forma de V. Baja la cabeza hacia el suelo y empuja."))
        items.Add(Ex("Remo con mancuernas a una mano", "Fuerza", "Tren superior", EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 65, False, False,
            "Apoya la mano libre y tira con el codo hacia atrás. Cambia de lado."))

        ' ------------------------------- METABÓLICO / FULL BODY -----------------------
        items.Add(Ex("Thruster con mancuernas", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "reps", 3, 10, Nothing, 25, False, False,
            "Sentadilla y press en un solo movimiento fluido. Mantén el core firme."))
        items.Add(Ex("Clean and press con mancuernas", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "reps", 3, 8, Nothing, 30, False, False,
            "Lleva las mancuernas a los hombros y después sobre la cabeza con control."))
        items.Add(Ex("Burpee", "Metabolico", "Acondicionamiento", 0, "reps", 3, 10, Nothing, 30, False, False,
            "Baja a plancha, vuelve con los pies y salta. Adapta el ritmo a tu nivel."))
        items.Add(Ex("Swing con mancuerna", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "reps", 3, 15, Nothing, 30, False, False,
            "Bisagra de cadera potente. La mancuerna sube por impulso de cadera, no de brazos."))
        items.Add(Ex("Snatch con mancuerna", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "reps", 3, 8, Nothing, 35, False, False,
            "Movimiento explosivo desde el suelo hasta arriba. Empieza ligero y prioriza técnica."))
        items.Add(Ex("Devil press", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "reps", 3, 8, Nothing, 35, False, False,
            "Burpee con mancuernas y press overhead. Mantén la espalda neutra."))
        items.Add(Ex("Man maker", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "reps", 3, 6, Nothing, 40, False, False,
            "Flexión, remo, clean y press. Reduce carga si pierdes técnica."))
        items.Add(Ex("Comba doble", "Metabolico", "Acondicionamiento", EquipmentInfo.Comba, "time", 3, Nothing, 30, 25, False, False,
            "Dos saltos por vuelta de cuerda. Si aún no la dominas, alterna con salto simple."))
        items.Add(Ex("Comba rápida", "Metabolico", "Acondicionamiento", EquipmentInfo.Comba, "time", 3, Nothing, 60, 25, False, False,
            "Ritmo alto y constante con saltos bajos. Respira de forma controlada."))
        items.Add(Ex("Comba cruzada", "Metabolico", "Acondicionamiento", EquipmentInfo.Comba, "time", 3, Nothing, 30, 25, False, False,
            "Cruza los brazos en cada vuelta. Mantén la cuerda cerca del cuerpo."))
        items.Add(Ex("Mountain climbers", "Metabolico", "Acondicionamiento", 0, "time", 3, Nothing, 40, 20, False, False,
            "En plancha, lleva rodillas al pecho de forma alterna y rápida."))
        items.Add(Ex("Box jump over", "Metabolico", "Acondicionamiento", EquipmentInfo.Cajon, "reps", 3, 8, Nothing, 35, False, False,
            "Salta sobre el cajón y baja al otro lado. Usa una altura segura."))
        items.Add(Ex("Farmer carry", "Metabolico", "Full body", EquipmentInfo.Mancuernas, "time", 3, Nothing, 40, 30, False, False,
            "Camina con mancuernas pesadas, torso erguido y pasos cortos."))
        items.Add(Ex("Thruster con barra", "Metabolico", "Full body", EquipmentInfo.Barra, "reps", 3, 10, Nothing, 35, False, False,
            "Sentadilla frontal y press sobre la cabeza. Mantén la barra cerca."))
        items.Add(Ex("Clean con barra", "Metabolico", "Full body", EquipmentInfo.Barra, "reps", 3, 8, Nothing, 35, False, False,
            "Movimiento explosivo de cadera para llevar la barra a los hombros."))
        items.Add(Ex("Snatch con barra", "Metabolico", "Full body", EquipmentInfo.Barra, "reps", 3, 6, Nothing, 40, False, False,
            "Ejercicio técnico. Empieza con carga ligera y prioriza la posición."))
        items.Add(Ex("Burpee over bar", "Metabolico", "Acondicionamiento", EquipmentInfo.Barra, "reps", 3, 6, Nothing, 35, False, False,
            "Burpee y salto lateral sobre la barra. Mantén la barra en el suelo."))
        items.Add(Ex("Jumping lunges", "Metabolico", "Acondicionamiento", 0, "reps", 3, 12, Nothing, 30, False, False,
            "Salta cambiando de pierna y aterriza con control. Alterna con zancada normal si hace falta."))
        items.Add(Ex("High knees", "Metabolico", "Acondicionamiento", 0, "time", 3, Nothing, 40, 20, False, False,
            "Rodillas altas a máxima velocidad controlada. Brazos activos."))
        items.Add(Ex("Plank jacks", "Metabolico", "Acondicionamiento", 0, "time", 3, Nothing, 30, 20, False, False,
            "En plancha, abre y cierra los pies sin mover la cadera."))

        ' ------------------------------------ CORE ------------------------------------
        items.Add(Ex("Plancha frontal", "Core", "Core", 0, "time", 3, Nothing, 40, 30, False, False,
            "Cuerpo recto, glúteos activos y abdomen firme. No aguantes la respiración."))
        items.Add(Ex("Plancha lateral", "Core", "Core", 0, "time", 3, Nothing, 30, 25, False, False,
            "Codo bajo el hombro y cadera elevada. Cambia de lado al terminar la serie."))
        items.Add(Ex("Hollow hold", "Core", "Core", 0, "time", 3, Nothing, 30, 25, False, False,
            "Tumbado, eleva hombros y piernas manteniendo la lumbar pegada al suelo."))
        items.Add(Ex("Dead bug", "Core", "Core", 0, "reps", 3, 10, Nothing, 25, False, False,
            "Extiende brazo y pierna contrarios sin arquear la lumbar. Alterna."))
        items.Add(Ex("Bird dog", "Core", "Core", 0, "reps", 3, 10, Nothing, 25, False, False,
            "En cuadrupedia, extiende brazo y pierna contrarios. Mantén la cadera estable."))
        items.Add(Ex("Russian twist con mancuerna", "Core", "Core", EquipmentInfo.Mancuernas, "reps", 3, 20, Nothing, 30, False, False,
            "Sentado con torso inclinado, gira el torso de lado a lado con control."))
        items.Add(Ex("Sit-up", "Core", "Core", 0, "reps", 3, 15, Nothing, 25, False, False,
            "Sube el torso con el abdomen, no con impulso de brazos."))
        items.Add(Ex("Elevación de piernas", "Core", "Core", 0, "reps", 3, 12, Nothing, 25, False, False,
            "Tumbado, sube las piernas juntas y bájalas sin despegar la lumbar."))
        items.Add(Ex("Plancha con toque de hombro", "Core", "Core", 0, "reps", 3, 20, Nothing, 25, False, False,
            "Plancha alta y toques alternos. Evita girar la cadera."))
        items.Add(Ex("V-up", "Core", "Core", 0, "reps", 3, 12, Nothing, 30, False, False,
            "Sube piernas y torso a la vez formando una V. Baja con control."))
        items.Add(Ex("Crunch con peso", "Core", "Core", EquipmentInfo.Mancuernas, "reps", 3, 15, Nothing, 25, False, False,
            "Sujeta una mancuerna ligera al pecho y sube el torso con control."))
        items.Add(Ex("Farmer march", "Core", "Core", EquipmentInfo.Mancuernas, "time", 3, Nothing, 40, 25, False, False,
            "Marcha en el sitio con mancuernas, costillas abajo y hombros atrás."))
        items.Add(Ex("Mountain climber lento", "Core", "Core", 0, "reps", 3, 20, Nothing, 25, False, False,
            "Versión controlada del mountain climber, sin rebotes."))
        items.Add(Ex("Superman hold", "Core", "Core", 0, "time", 3, Nothing, 30, 25, False, False,
            "Mantén brazos y piernas elevados sin forzar el cuello."))
        items.Add(Ex("Side plank dips", "Core", "Core", 0, "reps", 3, 12, Nothing, 25, False, False,
            "Plancha lateral con descenso de cadera controlado. Cambia de lado."))

        ' ------------------------------------ BOXEO -----------------------------------
        items.Add(Ex("Sombra jab-cross", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 180, 60, False, True,
            "Guardia alta y jab-cross fluido. Trabaja el ritmo sin bloquear la respiración."))
        items.Add(Ex("Sombra 1-2-3", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 180, 60, False, True,
            "Jab-cross-hook. Gira el torso y vuelve siempre a la guardia."))
        items.Add(Ex("Combinaciones 1-2-3-2", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 180, 60, False, True,
            "Jab-cross-hook-cross. Mantén las manos arriba y el mentón bajo."))
        items.Add(Ex("Trabajo de pies", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 180, 60, False, True,
            "Desplazamientos cortos, pasos ligeros y guardia constante."))
        items.Add(Ex("Sombra con desplazamiento", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 180, 60, False, True,
            "Combina golpes con entradas y salidas. Cambia de ángulo."))
        items.Add(Ex("Ráfagas de 10 golpes", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 120, 60, False, True,
            "Series cortas de 10 golpes con descanso activo moviéndote."))
        items.Add(Ex("Defensa slip-roll", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 120, 60, False, True,
            "Esquiva y rola la cabeza sin perder la guardia. Movimiento continuo."))
        items.Add(Ex("Comba boxeo", "Boxeo", "Boxeo", EquipmentInfo.Comba, "time", 3, Nothing, 180, 60, False, True,
            "Ritmo de boxeo con comba. Saltos bajos y hombros relajados."))
        items.Add(Ex("Shadow boxing con mancuernas ligeras", "Boxeo", "Boxeo", EquipmentInfo.Mancuernas, "time", 3, Nothing, 120, 60, False, True,
            "Mancuernas muy ligeras. Golpes lentos y controlados, sin bloquear los hombros."))

        ' Saco (0.156): asaltos de 3 minutos; WorkoutGenerator los pone juntos en el bloque «Boxeo · saco».
        items.Add(Ex("Técnica suave en saco", "Boxeo", "Boxeo", EquipmentInfo.Saco, "time", 1, Nothing, 180, 60, False, True,
            "Golpes sueltos al 50 %, sin buscar potencia. Cuida la guardia, la distancia y la muñeca recta."))
        items.Add(Ex("1-2 en saco", "Boxeo", "Boxeo", EquipmentInfo.Saco, "time", 1, Nothing, 180, 60, False, True,
            "Jab y directo de atrás. Gira la cadera en el segundo golpe y vuelve siempre a la guardia."))
        items.Add(Ex("Libre en el saco", "Boxeo", "Boxeo", EquipmentInfo.Saco, "time", 1, Nothing, 180, 60, False, True,
            "Combina los golpes que quieras y cambia el ritmo. No dejes de moverte entre combinaciones."))
        items.Add(Ex("Combate cercano en el saco", "Boxeo", "Boxeo", EquipmentInfo.Saco, "time", 1, Nothing, 180, 60, False, True,
            "Pegado al saco: ganchos y uppercuts cortos, codos cerrados y rodillas flexionadas."))
        items.Add(Ex("Jab + movimiento de pierna en el saco", "Boxeo", "Boxeo", EquipmentInfo.Saco, "time", 1, Nothing, 180, 60, False, True,
            "Lanza el jab y sal con un paso a un lado. Rodea el saco en los dos sentidos."))

        ' Asaltos sin material (0.175): 3 minutos y 1 de descanso. WorkoutGenerator respeta sus series; el
        ' calentamiento va al principio de los días de boxeo y los de compañero solo se añaden a mano.
        items.Add(Ex(BoxingWarmupKey, "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Movilidad de cuello, hombros y cadera, saltos suaves y golpes sueltos al aire. Ve subiendo el ritmo poco a poco."))
        items.Add(Ex("Sombra libre", "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Boxea contra un rival imaginario: golpes, esquivas y desplazamientos a tu ritmo, siempre con la guardia alta."))
        items.Add(Ex("Sombra con mucho movimiento de piernas", "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Muévete todo el asalto: entra, sal, gira y cambia de ángulo. Pocos golpes, sin cruzar los pies ni dejar de botar."))
        items.Add(Ex("Combinaciones básicas", "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Repite jab, jab-directo y jab-directo-gancho. Primero limpias y después más rápidas; vuelve a la guardia tras cada una."))
        items.Add(Ex("Combinaciones del día", "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Elige dos o tres combinaciones para hoy y repítelas todo el asalto, cambiando la velocidad y la distancia."))
        items.Add(Ex("Toques al cuerpo", "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Golpes al cuerpo: flexiona las rodillas para bajar, sin doblar la espalda, y protege la cara con la otra mano. En pareja, solo toques suaves."))
        items.Add(Ex("Escuela de combate", "Boxeo", "Boxeo", 0, "time", 1, Nothing, 180, 60, False, True,
            "Con un compañero: uno ataca con lo acordado y el otro defiende y responde. Con control y poca fuerza; cambiad los papeles a mitad."))
        items.Add(Ex("Sparring", "Boxeo", "Boxeo", 0, "time", 3, Nothing, 180, 60, False, True,
            "Combate controlado con un compañero, con guantes, casco y bucal. Intensidad pactada: se trabaja la técnica, no se busca hacer daño."))

        Return items
    End Function

    ''' <summary>Asalto de calentamiento de los días de boxeo (SeedKey, 0.175).</summary>
    Public Const BoxingWarmupKey As String = "Calentamiento boxeo"

    ''' <summary>Ejercicios que necesitan un compañero (SeedKey): el generador nunca los pone por su cuenta.</summary>
    Private Shared ReadOnly PartnerKeys As String() = {"Escuela de combate", "Sparring"}

    Private Shared Function KeyOf(item As ExerciseCatalogItem) As String
        Return If(String.IsNullOrEmpty(item.SeedKey), item.Name, item.SeedKey)
    End Function

    Public Shared Function NeedsPartner(item As ExerciseCatalogItem) As Boolean
        Return PartnerKeys.Contains(KeyOf(item), StringComparer.OrdinalIgnoreCase)
    End Function

    Public Shared Function IsBoxingWarmup(item As ExerciseCatalogItem) As Boolean
        Return String.Equals(KeyOf(item), BoxingWarmupKey, StringComparison.OrdinalIgnoreCase)
    End Function

    Private Shared Function Ex(name As String,
                               category As String,
                               focus As String,
                               equipmentMask As Integer,
                               metric As String,
                               sets As Integer,
                               reps As Integer?,
                               seconds As Integer?,
                               rest As Integer,
                               isWarmup As Boolean,
                               isBoxing As Boolean,
                               instructions As String) As ExerciseCatalogItem
        Return New ExerciseCatalogItem With {
            .Name = name,
            .Description = instructions,
            .Category = category,
            .FocusArea = focus,
            .EquipmentMask = equipmentMask,
            .MetricType = metric,
            .DefaultSets = sets,
            .DefaultReps = reps,
            .DefaultSeconds = seconds,
            .DefaultRestSeconds = WorkoutGenerator.ClampRest(rest),
            .IsWarmup = isWarmup,
            .IsBoxing = isBoxing,
            .Difficulty = 2,
            .Instructions = instructions,
            .IsActive = True
        }
    End Function

End Class

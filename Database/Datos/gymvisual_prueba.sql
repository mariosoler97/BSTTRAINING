/* =============================================================================
   BST Training · Animaciones de prueba de GymVisual (SOLO ENLACES)
   -----------------------------------------------------------------------------
   Pone en Exercises.MediaUrl la dirección de la animación de PRUEBA (con marca de
   agua) de GymVisual para evaluar si compensa comprar la licencia. No copia ninguna
   imagen: la app las carga desde gymvisual.com.

   87 de 101 ejercicios: 62 con animación del mismo ejercicio y 25 con una muy
   parecida (marcadas abajo como «parecida»). Los 14 sin equivalente se dejan vacíos.
   Solo rellena los que están vacíos: no pisa un vídeo o imagen puesto a mano.

   Requiere la columna Exercises.MediaUrl (versión 0.22.0 o posterior: se crea al
   arrancar la app o con el script 006).
   Para quitarlas todas: bloque «DESHACER» al final.
   ============================================================================= */
SET NOCOUNT ON;

IF COL_LENGTH(N'dbo.Exercises', N'MediaUrl') IS NULL
BEGIN
    RAISERROR(N'Falta la columna Exercises.MediaUrl: arranca la app 0.22.0 o posterior (o aplica el script 006) y vuelve a ejecutar.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @n INT = 0;
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/7/0/0/4/27004.gif' WHERE Name = N'Marcha en el sitio' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Marching On Spot (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/4/9/3/7/14937.gif' WHERE Name = N'Salto de tijera' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jumping Jack (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/4/9/3/4/14934.gif' WHERE Name = N'Skipping suave' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: High Knee Skips (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/4/8/8/2/14882.gif' WHERE Name = N'Talones al glúteo' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Butt Kicks (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/2/9/7/5297.gif' WHERE Name = N'Rodillas al pecho' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Knee to chest Stretch
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/5/0/4/0/15040.gif' WHERE Name = N'Rotaciones de cadera' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Standing Hip Circle (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/3/7/2/9/23729.gif' WHERE Name = N'Círculos de brazos' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Circles Arm (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/1/7/8/4/21784.gif' WHERE Name = N'Gato-camello' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Cat Cow Stretch
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/8/8/3/3/28833.gif' WHERE Name = N'Puente de glúteo' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Heel Glute Bridge (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/9/7/8/0/19780.gif' WHERE Name = N'Sentadilla al aire' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Air Squat (VERSION 2)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/7/4/0/6/7406.gif' WHERE Name = N'Zancada con rotación' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Lunge with Twist
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/6/6/3/1/6631.gif' WHERE Name = N'Movilidad de tobillo' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Ankle Circles
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/2/4/5/1/12451.gif' WHERE Name = N'Activación escapular' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Scapula Push-Up
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/8/4/9/20849.gif' WHERE Name = N'Comba suave' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Rope
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/4/0/9/6/2/40962.gif' WHERE Name = N'Movilidad de hombro con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Stick Shoulder Mobilization in Abduction (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/5/0/8/6/15086.gif' WHERE Name = N'Balanceo de pierna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Back Forward Leg Swings (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/2/5/1/5251.gif' WHERE Name = N'Sentadilla con salto suave' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Squat (VERSION 2)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/0/2/8/3/10283.gif' WHERE Name = N'Sentadilla goblet' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Goblet Squat
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/8/4/1/20841.gif' WHERE Name = N'Zancadas con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Lunge
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/7/6/4/2/7642.gif' WHERE Name = N'Peso muerto rumano con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Romanian Deadlift
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/9/7/3/9/9739.gif' WHERE Name = N'Sentadilla búlgara' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Bulgarian Split Squat (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/1/7/8/3/21783.gif' WHERE Name = N'Step-up al cajón' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Bodyweight Step-up on Stepbox
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/9/2/7/2/29272.gif' WHERE Name = N'Peso muerto con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Deadlift (side POV) (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/7/6/1/5761.gif' WHERE Name = N'Hip thrust en banca' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Barbell Hip Thrust
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/5/0/6/4/15064.gif' WHERE Name = N'Zancada alterna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Alternate Sprinter Lunge
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/6/7/1/7/6717.gif' WHERE Name = N'Elevación de talones' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Standing Calf Raise (On a staircase)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/6/9/1/2/16912.gif' WHERE Name = N'Salto al cajón' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Box (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/2/5/1/5251.gif' WHERE Name = N'Sentadilla con salto' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Squat (VERSION 2)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/4/7/7/5/4775.gif' WHERE Name = N'Buenos días con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Good Morning
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/4/2/7/9/3/42793.gif' WHERE Name = N'Curl femoral con mancuerna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Bodyweight Lying Alternate Legs Curl (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/2/6/4/1/12641.gif' WHERE Name = N'Peso muerto a una pierna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Single Leg Bodyweight Deadlift with Arm and Leg Extended (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/2/7/8/20278.gif' WHERE Name = N'Sentadilla sumo con mancuerna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Sumo Squat (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/9/6/9/9/29699.gif' WHERE Name = N'Press banca con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Bench Press (side POV)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/0/2/2/5022.gif' WHERE Name = N'Press banca con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Bench Press
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/9/1/0/1/9101.gif' WHERE Name = N'Flexiones' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Push up (With push up handles)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/4/9/7/2/24972.gif' WHERE Name = N'Flexiones inclinadas en banca' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Incline Push-up (on bench) (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/1/4/5/5145.gif' WHERE Name = N'Press militar con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Seated Shoulder Press (parallel grip)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/8/5/8/5858.gif' WHERE Name = N'Press militar con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Standing Military Press
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/4/8/6/7/4867.gif' WHERE Name = N'Fondos en banca' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Bench Dip (knees bent)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/0/2/8/0/10280.gif' WHERE Name = N'Aperturas con mancuernas en banca' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Fly
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/9/1/5/1/19151.gif' WHERE Name = N'Elevaciones laterales' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Lateral Raise
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/7/4/1/6/7416.gif' WHERE Name = N'Push press con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Push Press
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/0/1/1/5011.gif' WHERE Name = N'Flexiones declinadas en cajón' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Decline Push up (on stability ball)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/4/3/1/5431.gif' WHERE Name = N'Shoulder taps' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Shoulder Tap Push up
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/0/2/5/5025.gif' WHERE Name = N'Remo con mancuerna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Dumbbell Bent over Row
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/0/6/1/7/10617.gif' WHERE Name = N'Remo con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Bent Over Row
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/2/3/6/5236.gif' WHERE Name = N'Remo invertido en barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Inverted Row (VERSION 2)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/0/4/6/9/10469.gif' WHERE Name = N'Curl martillo' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Hammer Curls (with arm blaster)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/4/8/5/7/4857.gif' WHERE Name = N'Remo al mentón con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Upright Row (VERSION 2)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/1/6/4/9/11649.gif' WHERE Name = N'Pájaro con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Rear Delt Fly (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/5/0/5/2/15052.gif' WHERE Name = N'Superman' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Superman (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/9/8/5/6/19856.gif' WHERE Name = N'Flexiones diamante' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Diamond Push up
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/2/6/4/2/12642.gif' WHERE Name = N'Pike push-up' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Pike Push up
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/9/2/4/5924.gif' WHERE Name = N'Remo con mancuernas a una mano' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell One Arm Row (rack support)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/8/9/3/20893.gif' WHERE Name = N'Thruster con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Thruster
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/2/6/2/0/22620.gif' WHERE Name = N'Clean and press con mancuernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Clean and Press
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/8/9/6/6/8966.gif' WHERE Name = N'Burpee' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Burpee
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/5/0/0/6/15006.gif' WHERE Name = N'Swing con mancuerna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Swing
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/3/8/1/9/1/38191.gif' WHERE Name = N'Snatch con mancuerna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Dumbbell Hang Snatch
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/8/6/2/6/18626.gif' WHERE Name = N'Devil press' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Dumbbell Devils Press
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/2/9/8/7/22987.gif' WHERE Name = N'Comba doble' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Double Jump Rope (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/8/4/9/20849.gif' WHERE Name = N'Comba rápida' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Rope
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/6/9/8/0/26980.gif' WHERE Name = N'Mountain climbers' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Mountain Climber (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/7/1/1/3/17113.gif' WHERE Name = N'Box jump over' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Box Over (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/8/8/0/3/8803.gif' WHERE Name = N'Farmer carry' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Farmers walk
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/3/1/5/4/13154.gif' WHERE Name = N'Thruster con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Thruster
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/5/2/6/6/25266.gif' WHERE Name = N'Clean con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Barbell Hang Power Clean
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/4/4/4/20444.gif' WHERE Name = N'Snatch con barra' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Barbell Snatch
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/2/5/0/5250.gif' WHERE Name = N'Jumping lunges' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jump Split
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/3/7/2/3/23723.gif' WHERE Name = N'Plank jacks' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Plank Jack (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/2/7/1/0/12710.gif' WHERE Name = N'Plancha frontal' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Front Plank (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/3/4/7/8/9/34789.gif' WHERE Name = N'Hollow hold' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Hollow Hold (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/3/4/8/0/1/34801.gif' WHERE Name = N'Dead bug' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dead Bug (VERSION 3) (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/8/2/4/20824.gif' WHERE Name = N'Bird dog' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Bird Dog male
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/6/8/6/3/16863.gif' WHERE Name = N'Russian twist con mancuerna' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Dumbbell Russian Twist
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/8/5/9/5859.gif' WHERE Name = N'Elevación de piernas' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Lying Leg Raise
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/3/0/0/1/13001.gif' WHERE Name = N'Plancha con toque de hombro' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Kneeling Plank Tap Shoulder (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/7/2/2/7/27227.gif' WHERE Name = N'V-up' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: JackKnife (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/5/5/5/4/5554.gif' WHERE Name = N'Crunch con peso' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Weighted Crunch
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/8/8/0/3/8803.gif' WHERE Name = N'Farmer march' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Farmers walk
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/6/9/8/0/26980.gif' WHERE Name = N'Mountain climber lento' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Mountain Climber (female)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/5/0/5/2/15052.gif' WHERE Name = N'Superman hold' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Superman (male)
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/9/0/1/9/9019.gif' WHERE Name = N'Sombra jab-cross' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- exacta: Jab. Boxing
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/9/0/0/3/9003.gif' WHERE Name = N'Sombra 1-2-3' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Left Hook. Boxing
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/9/0/2/0/9020.gif' WHERE Name = N'Combinaciones 1-2-3-2' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Right Cross. Boxing
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/1/8/1/3/8/18138.gif' WHERE Name = N'Trabajo de pies' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Shuffle
UPDATE dbo.Exercises SET MediaUrl = N'https://gymvisual.com/img/p/2/0/8/4/9/20849.gif' WHERE Name = N'Comba boxeo' AND (MediaUrl IS NULL OR MediaUrl = N''); SET @n += @@ROWCOUNT; -- parecida: Jump Rope
PRINT CONCAT(N'Ejercicios con animación de prueba: ', @n);
GO

SET NOEXEC OFF;
GO

/* ---- DESHACER: quitar todas las animaciones de GymVisual ----------------------
UPDATE dbo.Exercises SET MediaUrl = NULL WHERE MediaUrl LIKE N'https://gymvisual.com/%';
------------------------------------------------------------------------------- */

/* Sin equivalente en GymVisual (se quedan vacíos):
   · Movilidad articular general
   · Sentadilla trasera con barra
   · Curl de bíceps con mancuernas
   · Man maker
   · Comba cruzada
   · Burpee over bar
   · High knees
   · Plancha lateral
   · Sit-up
   · Side plank dips
   · Sombra con desplazamiento
   · Ráfagas de 10 golpes
   · Defensa slip-roll
   · Shadow boxing con mancuernas ligeras
*/

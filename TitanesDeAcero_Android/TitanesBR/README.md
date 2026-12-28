# Titanes de Acero: Battle Royale

Battle royale en 3D con estilo pixel art, hecho en C# (.NET 8) con raylib, a partir de los
modelos, el arte, el sonido y las regiones de Titanes de Acero. Todo el arte y el audio se
genera por código.

Se juega sin conexión: los rivales y compañeros son bots. No tiene multijugador en línea.

## Cómo ejecutarlo

1. Instala el SDK de .NET 8 o superior: https://dotnet.microsoft.com/download
2. Abre una terminal en esta carpeta.
3. Ejecuta:

        dotnet run -c Release

La primera vez se descarga Raylib-cs, así que necesitas conexión a internet.

## Qué incluye

- **Modos:** Solo, Dúos, Tríos, Escuadrones, Resurgimiento, Clasificatoria y Campo de tiro.
  Partidas de 40 a 100 combatientes y 3 niveles de bots.
- **Isla** con 9 regiones, edificios, torres, tirolinas, plataformas de salto, cofres,
  cajas de suministro, bóveda con llave y un jefe neutral.
- **Despliegue** desde el avión, caída libre y planeador.
- **Zona** que se cierra en 6 fases.
- **14 armas** en 5 rarezas, con accesorios, 6 tipos de munición, escudos, curas y 4 granadas.
- **6 pilotos**, cada uno con habilidad táctica, pasiva y un Titán propio que se carga y cae
  del cielo.
- **4 vehículos:** buggy, aerodeslizador, tanque y caza.
- **Segundas oportunidades:** derribos y reanimación, estandartes, balizas, recompra y Gulag.
- **Economía:** contratos, dinero, tiendas de campo y caja con tu armamento.
- **Progreso:** experiencia, niveles, pase de 30 niveles, desafíos diarios, rangos,
  pinturas, estelas y estadísticas. No hay pagos con dinero real.

## Controles

| Tecla | Acción |
|---|---|
| W A S D | Moverse |
| Ratón o flechas | Apuntar |
| Clic izquierdo o J | Disparar |
| Clic derecho o K | Mirar por la mira |
| Shift | Correr |
| Espacio | Saltar del avión, saltar y trepar |
| Ctrl o C | Agacharse y deslizarse |
| R | Recargar |
| E | Usar, recoger, reanimar, entrar y salir de vehículos |
| 1, 2 o rueda | Cambiar de arma |
| 3 / 4 | Elegir cura / usarla |
| H / G | Elegir granada / lanzarla |
| Q | Habilidad táctica |
| F | Llamar al Titán |
| X | Cuchillada |
| Z o botón central | Marcar |
| Retroceso | Soltar el arma |
| M | Mapa (clic para marcar destino) |
| Tab | Mochila |
| V | Primera o tercera persona |
| Esc o P | Pausa |
| F11 | Pantalla completa |

Dentro del Titán: clic y clic derecho disparan cada brazo, Q da un impulso, C pisa y E sale.

También admite mando: palancas para moverte y apuntar, gatillos para disparar y usar la mira.

## Comprobaciones automáticas

    dotnet run -c Release -- --prueba

Juega partidas completas con bots en todos los modos, prueba el campo de tiro, hace partidas
con entradas aleatorias y verifica las reglas (derribos, estandartes, Gulag, Titán, victoria).
Añade `--rapida` para una versión corta.

## Guardado

El perfil se guarda en `TitanesDeAceroBR/perfil.json`, dentro de la carpeta de datos de
aplicación del usuario (en Windows, `%APPDATA%`). Bórralo para empezar de cero.

## Estado

Probado en Linux con raylib 5.5 compilado aparte, sin tarjeta de sonido. Falta probarlo en
Windows y macOS con el paquete Raylib-cs de NuGet, escuchar el audio y probar un mando físico.

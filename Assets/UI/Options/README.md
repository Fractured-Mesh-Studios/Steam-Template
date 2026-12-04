# Ventana de opciones

- `OptionsView.cs` / `Options.uxml` / `Options.uss`: la ventana (UI Toolkit).
- `GraphicsOptions.cs`: aplica y guarda las opciones gráficas. Se ejecuta solo al iniciar el juego.
- `Editor/GraphicsPlayModeGuard.cs`: al salir de Play Mode restaura los assets de URP y Quality.

## Niveles de calidad

Cada nivel de *Project Settings > Quality* tiene su asset en `Assets/Settings/PC`. Para ajustar un nivel,
editá ese asset: la ventana toma de ahí los valores base.

| | Very Low | Low | Medium | High | Very High | Ultra |
|---|---|---|---|---|---|---|
| Escala de render | 70% | 85% | 100% | 100% | 100% | 100% |
| Antialiasing | FXAA | FXAA | SMAA | TAA | TAA | TAA |
| Distancia de sombras | 30 m | 50 m | 80 m | 100 m | 120 m | 150 m |
| Cascadas / resolución | 1 / 1024 | 2 / 2048 | 3 / 2048 | 4 / 4096 | 4 / 4096 | 4 / 4096 |
| Sombras suaves | No | Baja | Media | Media | Alta | Alta |
| Oclusión ambiental | No | No | Baja | Media | Media | Alta |
| Texturas | 1/4 | 1/2 | Completa | Completa | Completa | Completa |

El antialiasing por nivel y la VRAM recomendada se definen en `GraphicsOptions.cs`.
El tonemapping y el bloom comunes a todos los niveles están en `PC_PostProcess.asset`.

## Cámaras

En juego se activa el post-proceso en todas las cámaras que dibujan en pantalla (FXAA, SMAA, TAA y el
tonemapping lo necesitan). Las que dibujan en una Render Texture no se modifican.

## Agregar una opción

1. Sumá la fila en `Options.uxml`.
2. Agregá la propiedad en `GraphicsOptions.cs` y aplicala en `Apply()`.
3. Conectala en `BindCallbacks()` y `RefreshGraphics()` de `OptionsView.cs`.

## Controles

Las acciones están en `Assets/Shared/Resources/GameControls.inputactions`. Cada acción de teclado o mouse que
agregues al mapa `Player` aparece sola en la pestaña Controls.

Para que el juego use las teclas del jugador, leé ese mismo asset:

- Con `InputProvider`: asigná `GameControls` y el mapa `Player`.
- Por código:

```csharp
InputAction jump = ControlsOptions.Actions.FindAction("Player/Jump");
jump.Enable();
if (jump.WasPressedThisFrame()) Jump();
```

La acción `Look` ya incluye la sensibilidad y el eje invertido: no los multipliques otra vez.

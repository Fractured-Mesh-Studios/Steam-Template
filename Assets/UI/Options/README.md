# Options window

- `OptionsView.cs` / `Options.uxml` / `Options.uss`: the window (UI Toolkit).
- `GraphicsOptions.cs`: applies and saves the graphics options. Runs by itself when the game starts.
- `ControlsOptions.cs`: key bindings, mouse sensitivity and inverted Y axis.
- `NetworkOptions.cs`: maximum ping and connection info.
- `Editor/GraphicsPlayModeGuard.cs`: restores the URP and Quality assets when leaving Play Mode.

## Quality levels

Each level in *Project Settings > Quality* has its own asset in `Assets/Settings/PC`. To adjust a level,
edit that asset: the window reads the base values from it.

| | Very Low | Low | Medium | High | Very High | Ultra |
|---|---|---|---|---|---|---|
| Render scale | 70% | 85% | 100% | 100% | 100% | 100% |
| Antialiasing | FXAA | FXAA | SMAA | TAA | TAA | TAA |
| Shadow distance | 30 m | 50 m | 80 m | 100 m | 120 m | 150 m |
| Cascades / resolution | 1 / 1024 | 2 / 2048 | 3 / 2048 | 4 / 4096 | 4 / 4096 | 4 / 4096 |
| Soft shadows | No | Low | Medium | Medium | High | High |
| Ambient occlusion | No | No | Low | Medium | Medium | High |
| Textures | 1/4 | 1/2 | Full | Full | Full | Full |

The antialiasing of each level and the recommended VRAM are defined in `GraphicsOptions.cs`.
The tonemapping and bloom shared by all levels are in `PC_PostProcess.asset`.

## Cameras

In game, post-processing is enabled on every camera that draws to the screen (FXAA, SMAA, TAA and
tonemapping need it). Cameras that draw to a Render Texture are not modified.

## Add an option

1. Add the row in `Options.uxml`.
2. Add the property in `GraphicsOptions.cs` and apply it in `Apply()`.
3. Connect it in `BindCallbacks()` and `RefreshGraphics()` in `OptionsView.cs`.

## Controls

The actions are in `Assets/Shared/Resources/GameControls.inputactions`. Every keyboard or mouse action that
you add to the `Player` map appears in the Controls tab by itself.

To use the player's keys in the game, read that same asset:

- With `InputProvider`: assign `GameControls` and the `Player` map.
- From code:

```csharp
InputAction jump = ControlsOptions.Actions.FindAction("Player/Jump");
jump.Enable();
if (jump.WasPressedThisFrame()) Jump();
```

The `Look` action already includes the sensitivity and the inverted axis: do not multiply them again.

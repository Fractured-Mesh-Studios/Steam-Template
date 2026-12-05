# Steam Multiplayer Template

A Unity template for multiplayer games on Steam. It includes everything around the gameplay: menus, rooms,
invitations, connection, options and builds. The player is an empty capsule, ready to be replaced by your game.

## Contents

1. [What is included](#what-is-included)
2. [Getting started](#getting-started)
3. [Project structure](#project-structure)
4. [How the game flows](#how-the-game-flows)
5. [Turn the template into your game](#turn-the-template-into-your-game)
6. [Network manager settings](#network-manager-settings)
7. [Gameplay recipes](#gameplay-recipes)
8. [Steam features](#steam-features)
9. [Menus, themes, audio and options](#menus-themes-audio-and-options)
10. [Languages](#languages)
11. [Testing](#testing)
12. [Building and publishing](#building-and-publishing)
13. [Troubleshooting](#troubleshooting)

## What is included

- **Rooms:** public, private or friends only, with password, player limit and game mode.
- **Room browser:** mode filter, estimated ping and automatic match search.
- **Waiting room:** Steam avatars, teams, ready state, map selection, invitations and kick.
- **Join checks on the host:** game version, free slots, kicked players, Steam lobby and password.
- **Options:** video, audio, controls with key rebinding, and network.
- **12 languages** with Unity Localization, with a language option in the menu.
- **Six graphics quality levels** for URP, from Very Low to Ultra.
- **Steam helpers:** achievements, stats, leaderboards and cloud saves.
- **Local mode:** test multiplayer on one PC without Steam.
- **Automated tests** and a script that builds the game and uploads it to Steam.

| Technology | Version or use |
|---|---|
| Unity | 6000.3.28f1 with URP 17.3 |
| Mirror | 96.0.1, included in `Assets/Mirror` |
| FizzySteamworks and Steamworks.NET | Connection through Steam |
| Unity Localization | 1.5.14 |
| UI Toolkit and `com.fms.*` packages | Menus, notifications, themes and base classes |

## Getting started

### Requirements

- Unity 6000.3.28f1 with Windows Build Support.
- [Git](https://git-scm.com) installed. Unity downloads several packages from GitHub.
- Steam open with your account. It is not needed in local mode.

### First run

1. Clone the repository and add the folder in Unity Hub.
2. Open the project and wait until the packages are installed.
3. Open `Assets/Scenes/Menu.unity` and press Play.
4. Click **Multiplayer**, then **Initialize Lobby**, and create a room.
5. Click **Start Match**. You should see a capsule on the test map.

One player is enough to start a match, so you can work alone.

## Project structure

| Path | Contents |
|---|---|
| `Assets/Scenes` | `Loading`, `Menu`, `Room` and `Online` (the test map) |
| `Assets/Network` | Connection, rooms, player prefabs and the `Tools > Multiplayer` menu |
| `Assets/Network/Resources/NetworkManager.prefab` | Main multiplayer settings |
| `Assets/UI` | One folder per window, with its code, layout (`.uxml`) and style (`.uss`) |
| `Assets/UI/Settings` | Color themes |
| `Assets/UI/Steam` | Steam startup, avatars, achievements and cloud saves |
| `Assets/Localization` | Languages and translation tables |
| `Assets/Shared` | Audio and the input actions |
| `Assets/Settings/PC` | URP assets for each quality level |
| `Deploy` | Build and upload script |

## How the game flows

```text
Loading -> Menu -> Room (waiting room) -> Map
            ^       ^                      |
            |       +-- Back to room ------+
            +---------- Leave -------------+
```

- One of the players is the **host**: their game is also the server. If the host leaves, the room closes for everyone.
- `GameNetworkManager` creates itself when the game starts. **Do not add a NetworkManager to any scene.**
- Each person has two objects. `RoomPlayer` holds their team and SteamID and lives until they leave.
  `Player` is the character and only exists during the match.
- Nobody can join after the match has started.

## Turn the template into your game

Follow these steps in order.

### 1. Set the name and version

In `Edit > Project Settings > Player`, change **Company Name**, **Product Name** and **Version**.

- The room browser only shows rooms with the same product name and version.
- Increase the version in every update, so players with different versions cannot join each other.

The main menu shows the version by itself. Change `GAME TITLE` and the studio name in
`Assets/UI/MainMenu/MainMenu.uxml`.

### 2. Set your Steam App ID

The template uses `480`, the sample game from Valve. It works for testing, but many developers share it.

When you have your own App ID:

1. Replace `480` in `steam_appid.txt`, in the project root.
2. In `Assets/UI/Steam/SteamManager.cs`, replace `AppId_t.Invalid` with your ID in this line:

   ```csharp
   if (SteamAPI.RestartAppIfNecessary(new AppId_t(1234560))) {
   ```

3. Restart Unity.

### 3. Replace the player

Open `Assets/Network/Player.prefab`, replace the capsule with your character and add your scripts.
Keep the `NetworkIdentity` component. See [Move the player](#move-the-player) for a first script.

### 4. Create your maps

1. Duplicate `Assets/Scenes/Online.unity`. It already has the spawn points, the camera and the match UI.
2. Build your map. Keep the `Match` object and at least one object with `NetworkStartPosition`.
3. Add the scene to the list in `File > Build Profiles`.
4. Open the `NetworkManager` prefab and add the scene to **Maps**.

The map now appears in the waiting room. The first map in the list is the default one.

### 5. Define the game modes and teams

In the `NetworkManager` prefab, edit **Game Modes** and **Teams**. The template shows them and lets players
choose, but the rules of each mode are part of your game.

### 6. Connect the Play button

**Play** only shows a notification. Add your single player start, or any other action, in `OnPlayClicked`,
in `Assets/UI/MainMenu/MainMenuView.cs`.

## Network manager settings

Select `Assets/Network/Resources/NetworkManager.prefab`.

| Field | Use |
|---|---|
| Player Prefab | Character created for each person in the match |
| Room Player Prefab | Person in the waiting room |
| Maps | Maps that the host can choose |
| Game Modes | Modes available to create and filter rooms |
| Teams | Number of teams. New players join the smallest one |
| Min Players | Players needed to start a match |
| Registered Spawnable Prefabs | Any other networked prefab created during the match |
| Send Rate | Network updates per second |

The player limit of each room is chosen in the **Create New Lobby** window.

## Gameplay recipes

New to Mirror? Three ideas cover most cases:

- `[SyncVar]`: a value that the server changes and every player receives.
- `[Command]`: a player asks the server to do something.
- `[ClientRpc]`: the server runs something on every player.

Let the server decide anything that matters, such as damage or score.

### Move the player

1. Create this script and add it to `Player.prefab`.
2. Add a `NetworkTransformReliable` component and set **Sync Direction** to **Client To Server**.

```csharp
using Mirror;
using UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float speed = 5f;
    private InputAction move;

    public override void OnStartLocalPlayer()
    {
        move = ControlsOptions.Actions.FindAction("Player/Move");
        move.Enable();
    }

    private void Update()
    {
        if (!isLocalPlayer) return;
        Vector2 input = move.ReadValue<Vector2>();
        transform.Translate(new Vector3(input.x, 0f, input.y) * (speed * Time.deltaTime));
    }
}
```

`ControlsOptions.Actions` uses the keys chosen by the player in the options window. The available actions are
`Move`, `Look`, `Jump`, `Sprint`, `Crouch`, `Interact`, `Attack`, `Aim` and `Reload`.

### Give the team to the character

Add this script to `Player.prefab`:

```csharp
using Mirror;

public class PlayerTeam : NetworkBehaviour
{
    [SyncVar] public int team;
}
```

Then add this method to `GameNetworkManager`:

```csharp
public override bool OnRoomServerSceneLoadedForPlayer(NetworkConnectionToClient conn, GameObject roomPlayer, GameObject gamePlayer)
{
    gamePlayer.GetComponent<PlayerTeam>().team = roomPlayer.GetComponent<RoomPlayer>().team;
    return true;
}
```

### Create objects during the match

1. Add a `NetworkIdentity` to the prefab.
2. Add the prefab to **Registered Spawnable Prefabs** in the `NetworkManager` prefab.
3. Create it on the server:

```csharp
GameObject item = Instantiate(prefab, position, Quaternion.identity);
NetworkServer.Spawn(item);
```

### End the match

Call this on the host to take everyone back to the waiting room:

```csharp
GameNetworkManager.instance.ReturnToRoom();
```

To leave the match, any player can call `GameNetworkManager.instance.Leave()`.

## Steam features

### Who can join a room

`GameAuthenticator` checks every player on the host. Steam friends of the host join without a password,
so that invitations work.

### Achievements, stats, leaderboards and cloud saves

```csharp
SteamProgress.Unlock("ACH_WIN_ONE_GAME");
SteamProgress.AddStat("NumGames");
SteamProgress.SubmitScore("Best Score", 1200);
SteamProgress.GetTopScores("Best Score", 10, scores => { });

SteamProgress.SaveToCloud("save.json", data);
if (SteamProgress.TryLoadFromCloud("save.json", out SaveData loaded)) { }
```

- Add `using UI;` at the top of the script.
- Create the achievements, stats and leaderboards in the Steamworks page of your game, with the same names.
- Enable Steam Cloud in Steamworks before using cloud saves.
- `SaveData` is your own class, marked with `[System.Serializable]`.
- Without Steam, or in local mode, these calls do nothing.

## Menus, themes, audio and options

### Add a window to the menu

1. In `Menu.unity`, duplicate an existing window, such as `Options`, and rename it.
2. Replace its script with your own class, based on `BaseView`.
3. Assign your `.uxml` file to its `UIDocument`.
4. Open it from another window with `controller.Next("ObjectName")`. Go back with `controller.Prev()`.

### Change the colors

The themes are the `.tss` files in `Assets/UI/Settings`. Edit one, or duplicate it and add the copy to the
`ThemeService` object in the `Menu` scene. Players choose the theme in the options window.

### Add an audio category

1. Open `Window > Audio Category Editor`, add the category and generate the code.
2. In `Assets/Shared/Settings/AudioMixerDefault.mixer`, create a group with the same name inside `Master`.
3. Expose its volume with the name `<Category>_Vol`, for example `Ambience_Vol`.

To let players change it, add its slider to the options window.

### Change the graphics or the controls

See the [options window guide](Assets/UI/Options/README.md).

### Change the loading screen

Select the `Loading` object in `Loading.unity` to edit the messages, their duration and the next scene.

## Languages

English, Spanish, Brazilian Portuguese, French, German, Italian, Polish, Russian, Turkish, Simplified Chinese,
Japanese and Korean. The first time, the game uses the language of the system, or English if it is not available.
Players change it in **Options > Video**, and the game remembers it.

Open `Window > Asset Management > Localization Tables` to edit the texts. Each screen has its own table:

| Table | Texts |
|---|---|
| `Loading` | Loading screen |
| `MainMenu` | Main menu and Steam card |
| `Lobby` | Room browser and room creation |
| `Room` | Waiting room and match |
| `Options` | Options window |
| `Messages` | Notifications, errors and the confirmation window |

The key of each text is the English text itself. If a translation is missing, the game shows the English text.

### Add a text

Add it to the table of its screen, with the English text as the key. Then connect it.

In a `.uxml` file:

```xml
<ui:Button text="PLAY">
    <Bindings>
        <UnityEngine.Localization.LocalizedString property="text" table="MainMenu" entry="PLAY"/>
    </Bindings>
</ui:Button>
```

In code:

```csharp
label.text = L10n.Get("Lobby", "{0} [LOCKED]", lobby.name);
```

Texts from code are translated when they are created. If a window can be open while the language changes,
update them in `LocalizationSettings.SelectedLocaleChanged`, like `OptionsView` does.

The names of your game modes go in the `Lobby` table. Map names are not translated.

### Add a screen

Click **New Table Collection** in the Localization Tables window, and turn on **Preload** for its tables.
If the layout belongs to a package and you cannot edit it, add the `DocumentTranslator` component next to its
`UIDocument` and write the name of the table.

### Add a language

1. In `Edit > Project Settings > Localization`, click **Locale Generator** and create the language.
2. Change its **Locale Name** to its own name, such as `Svenska`. This is the name shown in the options.
3. Open each table, add the language and write the texts.

To try a language without opening the options, run the game with `-language=fr`.

### Fonts

The default font covers the European languages. Chinese, Japanese and Korean use the fonts installed in Windows.
For the same look on every PC, or for other systems, import fonts with those characters, such as Noto Sans CJK,
and add them as fallbacks in the **Panel Text Settings** of `PanelSettingsSteam`.

## Testing

### Two players on one PC, without Steam

1. Turn on `Tools > Multiplayer > Local Mode (no Steam)`.
2. Click `Tools > Multiplayer > Build and Run Local Client`. This opens a second window of the game.
3. Press Play in the editor, with the `Menu` scene open, and create a room.
4. In the other window, open **Multiplayer** and click **Join** on **Local game**.

**Local game** is always listed, even if there is no room yet. Use `Run Another Local Client` to add more players,
and build again after changing the code or the scenes.

### With Steam

You need two PCs and two Steam accounts.

1. Turn off **Local Mode**.
2. Click `Tools > Multiplayer > Build Release`.
3. Copy `steam_appid.txt` next to `Builds/Windows/Game.exe`. It is needed when the game is not launched from Steam.
4. Send the folder to the other person and join from the room list or with an invitation.

### Automated tests

Open `Window > General > Test Runner`, select **EditMode** and run `MatchFlowTests`. They check the configuration
and play a full match: room, map, back to the room and back to the menu.

## Building and publishing

Close the project in Unity and run this in PowerShell, from the project root:

```powershell
.\Deploy\deploy.ps1
```

It runs the tests and creates the game in `Builds/Windows`. To upload it to Steam as well, install
[SteamCMD](https://developer.valvesoftware.com/wiki/SteamCMD) and add your data:

```powershell
.\Deploy\deploy.ps1 -SteamUser myuser -AppId 1234560 -DepotId 1234561
```

| Parameter | Use |
|---|---|
| `-SteamUser` | Steam account with permission to upload builds |
| `-AppId`, `-DepotId` | IDs of your game, from Steamworks |
| `-SteamCmd` | Path to `steamcmd.exe`, if it is not in the PATH |
| `-SkipTests` | Builds without running the tests |

The upload does not publish the game. Choose the branch for the build in the Steamworks page.

### Before publishing

- [ ] Your own App ID is in `steam_appid.txt` and `SteamManager.cs`.
- [ ] The company, product name and version are correct.
- [ ] All the maps are in the build list and in the `NetworkManager` prefab.
- [ ] Native speakers reviewed the translations you are going to publish.
- [ ] You tested a match with two Steam accounts.
- [ ] The build was made with `Build Release` or `deploy.ps1`, not with the local client option.

## Troubleshooting

| Problem | What to check |
|---|---|
| The buttons of the room browser do nothing | A scene contains a `NetworkManager`. Delete it |
| "Steam is not running" | Open Steam and restart the game. Outside Steam, `steam_appid.txt` must be next to the `.exe` |
| The other player does not see the room | Both need the same product name and version. Also check the mode filter and **Maximum Ping** in the options |
| "Could not connect to the host" in local mode | Create the room in the other window first |
| A text stays in English | Its key is missing in the table. It must be identical to the English text |
| A map does not load | Add the scene to the build list |
| An object only appears on the host | Add its prefab to **Registered Spawnable Prefabs** and create it with `NetworkServer.Spawn` |
| The character only moves on its own screen | Add `NetworkTransformReliable` with **Client To Server** |
| "Sharing violation" on `Canvas.log` | Several windows of the game share the same log file. It does not affect the game |

## License

[MIT](LICENSE)

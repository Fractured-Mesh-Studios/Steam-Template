using System;
using System.Collections;
using System.Linq;
using Mirror;
using NUnit.Framework;
using UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Run them from Window > General > Test Runner (EditMode).</summary>
public class MatchFlowTests
{
    private const string Menu = "Assets/Scenes/Menu.unity";
    private const string PreviousMode = "MatchFlowTests.LocalMode";

    private static GameNetworkManager Manager => GameNetworkManager.instance;

    [Test]
    public void NetworkManagerIsConfigured()
    {
        var manager = Resources.Load<GameObject>("NetworkManager").GetComponent<GameNetworkManager>();
        Assert.NotNull(manager.playerPrefab);
        Assert.NotNull(manager.roomPlayerPrefab);
        Assert.NotNull(manager.authenticator);
        Assert.IsNotEmpty(manager.maps);
        Assert.IsNotEmpty(manager.gameModes);

        var build = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        foreach (string scene in manager.maps.Append(manager.offlineScene).Append(manager.RoomScene))
            Assert.Contains(scene, build, "Scene missing from the build list");
    }

    [TestCase("gru=35+3,eze=12+1/13+1", "EZE (12 ms)")]
    [TestCase("", null)]
    public void NearestRegionIsParsed(string location, string expected) => Assert.AreEqual(expected, NetworkStats.GetNearest(location));

    [UnityTest]
    public IEnumerator HostCanPlayAFullMatch()
    {
        SessionState.SetBool(PreviousMode, LocalMode.EnabledInEditor);
        LocalMode.EnabledInEditor = true;
        EditorSceneManager.OpenScene(Menu);
        yield return new EnterPlayMode();

        // Two rounds: the second one checks that a new room can be created after leaving.
        for (int round = 0; round < 2; round++)
        {
            yield return WaitFor(() => Manager && SceneManager.GetActiveScene().path == Menu, "menu");
            SteamLobby.instance.CreateLobby(SteamLobby.LobbyType.Public, "Test", "", 4, "");
            yield return WaitFor(() => Manager.roomSlots.Count == 1 && Manager.CanStartMatch, "room");

            Manager.StartMatch();
            yield return WaitFor(() => SceneManager.GetActiveScene().path == Manager.maps[0] && HasGamePlayer(), "match");

            Manager.ReturnToRoom();
            yield return WaitFor(() => SceneManager.GetActiveScene().path == Manager.RoomScene && Manager.CanStartMatch, "return to room");

            Manager.Leave();
            yield return WaitFor(() => !NetworkServer.active && SceneManager.GetActiveScene().path == Menu, "leave");
        }

        yield return new ExitPlayMode();
    }

    [TearDown]
    public void RestoreLocalMode()
    {
        if (!Application.isPlaying) LocalMode.EnabledInEditor = SessionState.GetBool(PreviousMode, LocalMode.EnabledInEditor);
    }

    private static bool HasGamePlayer() =>
        NetworkClient.localPlayer && !NetworkClient.localPlayer.GetComponent<RoomPlayer>();

    private static IEnumerator WaitFor(Func<bool> condition, string step)
    {
        double limit = EditorApplication.timeSinceStartup + 20;
        while (!condition())
        {
            if (EditorApplication.timeSinceStartup > limit) Assert.Fail($"Timeout waiting for: {step}");
            yield return null;
        }
    }
}

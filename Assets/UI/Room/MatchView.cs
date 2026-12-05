using Mirror;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>The minimum needed during a match: leave, return to the room (host) and connection info.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MatchView : BaseFrameworkComponent
    {
        public override void OnEnableSafe()
        {
            GetElement<Button>("Leave").clicked += () => GameNetworkManager.instance.Leave();

            var back = GetElement<Button>("BackToRoom");
            back.clicked += () => GameNetworkManager.instance.ReturnToRoom();
            back.style.display = NetworkServer.active ? DisplayStyle.Flex : DisplayStyle.None;

            var stats = GetElement<Label>("Stats");
            stats.schedule.Execute(() => stats.text = NetworkOptions.ShowStats ? NetworkStats.Summary : "").Every(500);
        }

        public override void OnDisableSafe() { }
    }
}

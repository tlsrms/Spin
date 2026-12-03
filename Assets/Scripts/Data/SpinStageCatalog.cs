using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    [CreateAssetMenu(menuName = "SPIN/Stage Catalog", fileName = "StageCatalog")]
    public sealed class SpinStageCatalog : ScriptableObject
    {
        [SerializeField] private SpinChapter[] chapters = Array.Empty<SpinChapter>();
        [SerializeField] private string selectionScene = "Assets/Scenes/StageSelect.unity";
        [SerializeField] private string gameplayScene = "Assets/Scenes/SpinPrototype.unity";
        [SerializeField] private string hubScene = "Assets/Scenes/BroadcastHub.unity";

        public IReadOnlyList<SpinChapter> Chapters => chapters;
        public string SelectionScene => selectionScene;
        public string GameplayScene => gameplayScene;
        public string HubScene => hubScene;
    }
}

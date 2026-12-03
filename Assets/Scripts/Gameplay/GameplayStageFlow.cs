using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spin.Rhythm
{
    public sealed class GameplayStageFlow : MonoBehaviour
    {
        [SerializeField] private RhythmSession session;
        [SerializeField] private RhythmKeyboardInput keyboardInput;
        [SerializeField] private SpinStageCatalog catalog;
        private bool leaving;

        private void OnEnable() => session.ExitRequested += ReturnToSelection;
        private void OnDisable() => session.ExitRequested -= ReturnToSelection;

        private void Start()
        {
            // Opening the gameplay scene directly still uses its own assigned track and Space to start.
            if (StageSelectionState.ConsumePlay(out SpinTrack track) && session.LoadTrack(track)) session.StartRun();
        }

        public void ReturnToSelection()
        {
            if (leaving) return;
            if (catalog == null || !Application.CanStreamedLevelBeLoaded(catalog.SelectionScene))
            {
                Debug.LogError("SPIN: Add the catalog's selection scene to the active Build Profile scene list.", this);
                return;
            }

            leaving = true;
            session.Pause();
            keyboardInput.enabled = false;
            StageSelectionState.Select(session.Track);
            StageSelectionState.RememberView(true);
            StageSelectionState.CancelPlay();
            StageSelectionState.RequestReturn();
            try
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(catalog.SelectionScene, LoadSceneMode.Single);
                if (load == null) throw new InvalidOperationException("Scene load did not start.");
            }
            catch (Exception error)
            {
                leaving = false;
                keyboardInput.enabled = true;
                Debug.LogException(error, this);
            }
        }
    }
}

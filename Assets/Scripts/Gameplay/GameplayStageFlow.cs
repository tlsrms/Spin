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

        private void OnEnable() => session.ExitRequested += ReturnToHub;
        private void OnDisable() => session.ExitRequested -= ReturnToHub;

        private void Start()
        {
            // Opening the gameplay scene directly still uses its own assigned track and Space to start.
            if (StageSelectionState.ConsumePlay(out SpinTrack track) && session.LoadTrack(track)) session.StartRun();
        }

        public void ReturnToHub()
        {
            if (leaving) return;
            if (catalog == null || !Application.CanStreamedLevelBeLoaded(catalog.HubScene))
            {
                Debug.LogError("SPIN: Add the broadcast hub to the active Build Profile scene list.", this);
                return;
            }

            leaving = true;
            session.Pause();
            keyboardInput.enabled = false;
            StageSelectionState.Select(session.Track);
            StageSelectionState.RememberView(true);
            StageSelectionState.CancelPlay();
            try
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(catalog.HubScene, LoadSceneMode.Single);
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

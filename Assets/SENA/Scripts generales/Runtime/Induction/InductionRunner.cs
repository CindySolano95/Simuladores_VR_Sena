using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Runtime
{
    /// <summary>
    /// Entrada común: bienvenida, entrenamiento cero, pausa de ajuste y pasillo.
    /// Al volver de un módulo entra directo al pasillo.
    /// </summary>
    public sealed class InductionRunner : MonoBehaviour
    {
        private const float TickSeconds = 0.25f;
        private const float SlowGuide = 2f;

        [SerializeField] private InductionDefinition data;
        [SerializeField] private RouteDefinition route;
        [SerializeField] private PlayerRig player;
        [SerializeField] private ScreenFader fader;

        [Header("Escenario")]
        [SerializeField] private Ambience ambience;
        [SerializeField] private AmbienceLook welcomeLook;
        [SerializeField] private AmbienceLook trainingLook;
        [SerializeField] private AmbienceLook breakLook;
        [SerializeField] private AmbienceLook hallwayLook;
        [SerializeField] private GameObject hallway;
        [SerializeField] private PortalView[] portals;
        [Tooltip("Mesa con los objetos de todas las prácticas.")]
        [SerializeField] private GameObject training;
        [SerializeField] private Practice[] practices;

        [Header("Lugares")]
        [SerializeField] private Transform personSpot;
        [SerializeField] private Transform panelSpot;
        [SerializeField] private Transform cardSpot;

        [Header("Paneles")]
        [SerializeField] private WelcomePanel welcome;
        [SerializeField] private PracticePanel practicePanel;
        [SerializeField] private DialogPanel dialog;
        [SerializeField] private DialogPanel breakPanel;
        [SerializeField] private DialogPanel card;
        [SerializeField] private SubtitlePanel subtitles;
        [SerializeField] private PauseMenu pauseMenu;

        private readonly WaitForSeconds _tick = new WaitForSeconds(TickSeconds);
        private Transform _panels;
        private bool _paused;

        public InductionStage Stage { get; private set; }
        public int PracticeIndex { get; private set; } = -1;

        private FloatingPanel[] Panels => new FloatingPanel[] { welcome, practicePanel, dialog, breakPanel, subtitles, pauseMenu };

        private void OnEnable()
        {
            player.Calibrated += PlacePanels;
            player.MenuPressed += ToggleMenu;
            pauseMenu.Resumed += Resume;
            pauseMenu.RepeatRequested += RepeatInstruction;
        }

        private void OnDisable()
        {
            player.Calibrated -= PlacePanels;
            player.MenuPressed -= ToggleMenu;
            pauseMenu.Resumed -= Resume;
            pauseMenu.RepeatRequested -= RepeatInstruction;
        }

        private IEnumerator Start()
        {
            fader.SetBlack();
            foreach (FloatingPanel panel in Panels) panel.Hide();
            card.Hide();
            hallway.SetActive(false);
            foreach (Practice practice in practices) practice.Prepare();
            training.SetActive(false);
            // Deja que el seguimiento del visor se estabilice antes de ubicar a la persona.
            yield return new WaitForSeconds(1f);

            if (!VisitSession.InductionDone)
            {
                yield return Welcome();
                yield return Train();
                yield return Break();
                VisitSession.InductionDone = true;
            }
            yield return Hallway();
        }

        private IEnumerator Welcome()
        {
            yield return Enter(InductionStage.Welcome, welcomeLook, 3f);
            subtitles.Show(data.welcomeVoice);
            yield return welcome.ShowAndWait(data, VisitSession.Code, "Continuar");
        }

        private IEnumerator Train()
        {
            yield return fader.FadeOut();
            training.SetActive(true);
            yield return Enter(InductionStage.Training, trainingLook);
            for (int i = 0; i < practices.Length; i++) yield return Run(i);
            practicePanel.Hide();
            Stage = InductionStage.MenuHelp;
            yield return dialog.ShowAndWait("Entrenamiento cero", data.menuTitle, data.menuText, "Entendido");
        }

        private IEnumerator Run(int index)
        {
            PracticeIndex = index;
            Practice practice = practices[index];
            practicePanel.Show(index, data.practices[index]);
            practice.Begin();

            float idle = 0f;
            int repeats = 0;
            while (!practice.IsDone || _paused)
            {
                yield return _tick;
                if (_paused || practice.IsDone) continue;
                idle += TickSeconds;
                if (idle < data.repeatAfterSeconds) continue;
                idle = 0f;
                practice.ShowGuide(SlowGuide);
                if (++repeats > data.repeatsBeforeHelp) practicePanel.SetInstruction(data.helpText);
            }

            practicePanel.Check(index);
            player.Vibrate();
            if (practice.PanelSpotAfter != null) MovePanels(practice.PanelSpotAfter);
            yield return new WaitForSeconds(1.2f);
            // Si abrió el menú justo al terminar, se espera a que lo cierre.
            while (_paused) yield return _tick;
            practice.End();
        }

        private IEnumerator Break()
        {
            yield return fader.FadeOut();
            training.SetActive(false);
            yield return Enter(InductionStage.Break, breakLook);
            subtitles.Show(data.breakVoice);
            yield return breakPanel.ShowAndWait("Entrenamiento cero completado", data.breakTitle, data.breakText, "Continuar");
        }

        private IEnumerator Hallway()
        {
            PortalDefinition next = route.Next;
            yield return fader.FadeOut();
            hallway.SetActive(true);
            for (int i = 0; i < portals.Length; i++) portals[i].Show(route.portals[i], route.portals[i] == next);
            yield return Enter(InductionStage.Hallway, hallwayLook);

            if (next == null)
            {
                yield return card.ShowAndWait("Recorrido", data.finishedTitle, data.finishedText, "Terminar");
                VisitSession.Reset();
                yield return Leave(SceneManager.GetActiveScene().name);
                yield break;
            }

            subtitles.Show(VisitSession.HasCompletedModules ? string.Format(data.nextVoice, next.title) : data.hallwayVoice);
            yield return card.ShowAndWait($"Módulo {next.number} de {route.portals.Count}", next.title, $"{next.role}\n{next.minutes} min aprox.", "Entrar");
            yield return Leave(next.scene);
        }

        private IEnumerator Enter(InductionStage stage, AmbienceLook look, float fadeSeconds = 0f)
        {
            yield return fader.FadeOut();
            subtitles.Hide();
            ambience.Apply(look);
            player.MoveTo(personSpot);
            MovePanels(panelSpot);
            Stage = stage;
            yield return fader.FadeIn(fadeSeconds);
        }

        /// <summary>La escena se prepara con la vista abierta; solo queda en negro el cambio.</summary>
        private IEnumerator Leave(string scene)
        {
            Stage = InductionStage.Leaving;
            subtitles.Show("Preparando el escenario…");
            AsyncOperation loading = SceneLoader.Load(scene);
            loading.allowSceneActivation = false;
            while (loading.progress < 0.9f) yield return null;
            yield return fader.FadeOut();
            loading.allowSceneActivation = true;
        }

        private void MovePanels(Transform spot)
        {
            _panels = spot;
            PlacePanels();
        }

        private void PlacePanels()
        {
            if (_panels == null) return;
            foreach (FloatingPanel panel in Panels) panel.MoveTo(_panels, player.EyeHeight);
            card.MoveTo(cardSpot, player.EyeHeight);
        }

        private void ToggleMenu()
        {
            if (_paused) Resume();
            else if (Stage == InductionStage.Training && PracticeIndex >= 0)
            {
                _paused = true;
                practicePanel.Hide();
                pauseMenu.Show();
            }
        }

        private void Resume()
        {
            _paused = false;
            pauseMenu.Hide();
            practicePanel.Restore();
        }

        private void RepeatInstruction()
        {
            Resume();
            if (practices[PracticeIndex].IsDone) return;
            practicePanel.Show(PracticeIndex, data.practices[PracticeIndex]);
            practices[PracticeIndex].ShowGuide(SlowGuide);
        }
    }
}

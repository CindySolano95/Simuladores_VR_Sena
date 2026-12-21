using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Tablero de la tarea: anillo de tiempo, lista que se marca, avance del módulo y mensajes con sonido.</summary>
    public sealed class TaskHud : MonoBehaviour
    {
        private const float NoticeSeconds = 6f;
        private const float FullHeight = 800f;
        private const float HeaderHeight = 223f;
        private const float RowHeight = 58f;
        private const float FooterHeight = 100f;

        [SerializeField] private GameObject root;
        [SerializeField] private UiTheme theme;
        [SerializeField] private RectTransform frame;
        [SerializeField] private TextMeshProUGUI kicker;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI clock;
        [SerializeField] private Image ring;
        [SerializeField] private StepView[] steps;
        [SerializeField] private RectTransform segmentsRoot;
        [SerializeField] private Image[] segments;
        [SerializeField] private GameObject noticeRoot;
        [SerializeField] private Image noticeFrame;
        [SerializeField] private Image noticeIcon;
        [SerializeField] private TextMeshProUGUI notice;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip noticeClip;
        [SerializeField] private AudioClip stepClip;

        private Coroutine _noticeRoutine;

        public string LastNotice { get; private set; } = string.Empty;
        public bool IsNoticeVisible => noticeRoot.activeSelf;

        /// <summary>La lista va a un lado y los avisos quedan al frente.</summary>
        public void MoveTo(Transform board, Transform front)
        {
            transform.SetPositionAndRotation(board.position, board.rotation);
            noticeRoot.transform.SetPositionAndRotation(front.position, front.rotation);
        }

        public void Show(string overline, string heading, IReadOnlyList<string> labels, int taskIndex)
        {
            root.SetActive(true);
            noticeRoot.SetActive(false);
            kicker.text = overline;
            title.text = heading;
            for (int i = 0; i < steps.Length; i++)
            {
                bool used = i < labels.Count;
                steps[i].gameObject.SetActive(used);
                if (used) steps[i].Show(labels[i], theme.stepPending);
            }
            for (int i = 0; i < segments.Length; i++)
                segments[i].sprite = i < taskIndex ? theme.segmentDone : i == taskIndex ? theme.segmentCurrent : theme.segmentPending;
            Fit(labels.Count);
        }

        /// <summary>El tablero solo ocupa lo que necesita la lista; el borde superior queda fijo.</summary>
        private void Fit(int rows)
        {
            float height = HeaderHeight + rows * RowHeight + FooterHeight;
            frame.sizeDelta = new Vector2(frame.sizeDelta.x, height);
            frame.anchoredPosition = new Vector2(0f, (FullHeight - height) / 2f);
            segmentsRoot.anchoredPosition = new Vector2(0f, FullHeight / 2f - height + FooterHeight / 2f);
        }

        public void Hide()
        {
            root.SetActive(false);
            noticeRoot.SetActive(false);
        }

        /// <summary>Verde: lo que falta para la meta. Ámbar: lo que va de la tolerancia.</summary>
        public void SetClock(float elapsed, float goal, float limit)
        {
            bool late = elapsed >= goal;
            ring.sprite = late ? theme.ringTolerance : theme.ringGoal;
            ring.fillAmount = late ? (elapsed - goal) / (limit - goal) : 1f - elapsed / goal;
            if (late) clock.SetText("+{0} s", Mathf.FloorToInt(elapsed - goal));
            else clock.SetText("{0} s", Mathf.CeilToInt(goal - elapsed));
        }

        public void CheckStep(int index)
        {
            if (index >= steps.Length) return;
            steps[index].Check(theme.stepDone);
            audioSource.PlayOneShot(stepClip);
        }

        /// <param name="spokenSeconds">Duración de la voz: el texto se queda al menos mientras suena.</param>
        public void Notify(string message, NoticeKind kind = NoticeKind.Warning, float spokenSeconds = 0f)
        {
            LastNotice = message;
            NoticeStyle style = theme.Notice(kind);
            noticeFrame.sprite = style.frame;
            noticeIcon.sprite = style.icon;
            noticeIcon.color = style.color;
            notice.text = message;
            audioSource.PlayOneShot(noticeClip);
            if (_noticeRoutine != null) StopCoroutine(_noticeRoutine);
            _noticeRoutine = StartCoroutine(ShowNotice(Mathf.Max(NoticeSeconds, spokenSeconds)));
        }

        private IEnumerator ShowNotice(float seconds)
        {
            noticeRoot.SetActive(true);
            yield return new WaitForSeconds(seconds);
            noticeRoot.SetActive(false);
            _noticeRoutine = null;
        }
    }
}

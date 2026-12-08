using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Colores, letras y piezas compartidas. Se llena desde el archivo de tema con SENA > Interfaz > Actualizar.</summary>
    [CreateAssetMenu(menuName = "SENA/Tema de interfaz", fileName = "Tema")]
    public sealed class UiTheme : ScriptableObject
    {
        [Header("Colores")]
        public Color text = Color.white;
        [Tooltip("Texto sobre paneles claros.")]
        public Color darkText;
        public Color ink;
        public Color kicker;
        [Tooltip("Siluetas y brillo de destino.")]
        public Color guide;
        public Color attention;

        [Header("Letra")]
        public TMP_FontAsset regular;
        public TMP_FontAsset bold;
        public TMP_FontAsset extraBold;

        [Header("Tablero")]
        public Sprite stepPending;
        public Sprite stepDone;
        public Sprite segmentPending;
        public Sprite segmentCurrent;
        public Sprite segmentDone;
        public Sprite ringGoal;
        public Sprite ringTolerance;

        [Header("Mensajes")]
        public NoticeStyle warning;
        public NoticeStyle block;
        public NoticeStyle ok;

        public NoticeStyle Notice(NoticeKind kind) => kind == NoticeKind.Ok ? ok : kind == NoticeKind.Block ? block : warning;
    }
}

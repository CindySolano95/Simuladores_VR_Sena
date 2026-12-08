using System.IO;
using System.Linq;
using Autohand;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Arma la escena de entrada dentro del domo. Al reconstruirla se pierden los cambios hechos a mano en ella.</summary>
    public static partial class BienvenidaSceneBuilder
    {
        public const string ScenePath = "Assets/SENA/Bienvenida/Escenas/Bienvenida.unity";
        public const string Generated = "Assets/SENA/Bienvenida/Generado";
        private const string DomePath = "Assets/SENA/domo.fbx";
        private const float DomeScale = 3f;

        private static AutoHandRig _rig;
        private static AutoHandPlayer _player;

        [MenuItem("SENA/Bienvenida/1. Reconstruir escena")]
        private static void BuildFromMenu()
        {
            const string warning = "Se reemplaza Bienvenida.unity y se pierden los cambios hechos a mano en ella.";
            if (EditorUtility.DisplayDialog("Reconstruir escena", warning, "Reconstruir", "Cancelar")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            Output = Generated;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            InductionDefinition data = BienvenidaData.Induction;
            RouteDefinition route = BienvenidaData.Route;

            BuildLight();
            Transform flow = Node(null, "Flujo", Vector3.zero);
            _rig = Player(flow, out ScreenFader fader);
            _player = Object.FindAnyObjectByType<AutoHandPlayer>();
            Transform places = Node(null, "Lugares", Vector3.zero);
            Node(places, "Sumako (espacio reservado)", new Vector3(1.15f, 0f, 1.8f), new Vector3(0f, 205f, 0f));

            InductionRunner runner = flow.gameObject.AddComponent<InductionRunner>();
            Set(runner, "data", data);
            Set(runner, "route", route);
            Set(runner, "player", _rig);
            Set(runner, "fader", fader);
            Set(runner, "ambience", BuildDome());
            Set(runner, "welcomeLook", Look("#00304D", "#005A3C", "#1E7A1E", "#FFFFFF38", "#39A90000"));
            Set(runner, "trainingLook", Look("#A3B4BC", "#8A9DA6", "#788C96", "#FFFFFF40", "#39A900A6"));
            Set(runner, "breakLook", Look("#33505F", "#2A4453", "#3D5B69", "#FFFFFF1F", "#39A90059"));
            Set(runner, "hallwayLook", Look("#9FB1BB", "#869AA5", "#748995", "#FFFFFF40", "#39A900A6"));
            Set(runner, "personSpot", Node(places, "Persona", Vector3.zero));
            Set(runner, "panelSpot", Node(places, "Paneles", new Vector3(0f, 0f, 1.45f)));
            Set(runner, "cardSpot", Node(places, "Tarjeta", new Vector3(0f, 0f, 2.3f)));

            Transform hallway = Node(null, "Pasillo", Vector3.zero);
            Set(runner, "hallway", hallway.gameObject);
            Set(runner, "portals", BuildPortals(hallway, route.portals.Count));
            Transform training = Node(null, "Entrenamiento cero", Vector3.zero);
            Practice[] practices = BuildPractices(training);
            Set(runner, "training", training.gameObject);
            Set(runner, "practices", practices);

            Set(runner, "welcome", BienvenidaPanels.Welcome());
            Set(runner, "practicePanel", BienvenidaPanels.Practice(practices.Length));
            Set(runner, "dialog", CommonPanels.Dialog());
            Set(runner, "breakPanel", BienvenidaPanels.Break(practices.Length));
            Set(runner, "card", BienvenidaPanels.Card());
            Set(runner, "subtitles", BienvenidaPanels.Subtitles());
            Set(runner, "pauseMenu", CommonPanels.Pause());

            HoverFeedback hover = flow.gameObject.AddComponent<HoverFeedback>();
            Set(hover, "player", _rig);
            Set(hover, "audioSource", BienvenidaPanels.Audio(flow.gameObject, "HighlightSound.mp3", 0.35f));

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        private static void BuildLight()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.8f, 0.83f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.63f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.44f, 0.45f);
            RenderSettings.fog = false;
            Light light = Node(null, "Luz principal", Vector3.up * 3f, new Vector3(50f, 30f, 0f)).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.6f;
            light.shadows = LightShadows.None;
        }

        /// <summary>El domo se centra en el piso: se ve su mitad superior y el horizonte coincide con el borde del piso.</summary>
        private static Ambience BuildDome()
        {
            Transform root = Node(null, "Domo", Vector3.zero);
            var dome = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DomePath), root);
            dome.transform.localScale = Vector3.one * DomeScale;
            Renderer shell = dome.GetComponentInChildren<Renderer>();
            shell.sharedMaterial = Mat("Domo", "SENA/Domo", UnityEngine.Color.white);
            shell.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject floor = Shape(root, "Piso", PrimitiveType.Quad, Vector3.zero, Vector3.one * 18f, Mat("Piso", "SENA/Piso", UnityEngine.Color.white), new Vector3(90f, 0f, 0f));
            BoxCollider ground = Node(root, "Piso_Colision", Vector3.down * 0.1f).gameObject.AddComponent<BoxCollider>();
            ground.size = new Vector3(18f, 0.2f, 18f);

            Ambience ambience = root.gameObject.AddComponent<Ambience>();
            Set(ambience, "dome", shell);
            Set(ambience, "floor", floor.GetComponent<Renderer>());
            return ambience;
        }

        private static AmbienceLook Look(string top, string horizon, string center, string rings, string band) =>
            new AmbienceLook { top = Html(top), horizon = Html(horizon), floorCenter = Html(center), rings = Html(rings), band = Html(band) };

        private static Color Html(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return color;
        }
    }
}

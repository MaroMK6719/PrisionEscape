using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Platybytes.Guardias.EditorTools
{
    // Menú del editor: "Platybytes > Mata Guardias > Crear escena".
    // Crea la escena del minijuego con lo necesario para AR (AR Session y XR Origin con detección de planos)
    // y la añade al final de la lista de escenas de la build, sin quitar las de los demás.
    // Si AR Foundation no está instalado o ARCore no está activado, crea la escena solo en modo simulación.
    public static class MataGuardiasSetup
    {
        public const string RutaEscena = "Assets/Platybytes/MataGuardias/Escena/MataGuardias.unity";

        [MenuItem("Platybytes/Mata Guardias/Crear escena")]
        static void CrearEscena()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(RutaEscena))
            {
                if (!EditorUtility.DisplayDialog("Mata Guardias", "La escena ya existe. ¿Quieres borrarla y crearla de nuevo?", "Sí, crearla de nuevo", "Cancelar")) return;
                AssetDatabase.DeleteAsset(RutaEscena);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Objetos de AR Foundation, con los mismos menús que se usarían a mano (GameObject > XR > ...)
            bool hayAR = EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session");
            if (hayAR) hayAR = EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)");

            if (hayAR && Selection.activeGameObject != null)
            {
                // Detección de superficies y rayos contra ellas, en el XR Origin
                GameObject origen = Selection.activeGameObject;
                Anadir(origen, "UnityEngine.XR.ARFoundation.ARPlaneManager, Unity.XR.ARFoundation");
                Anadir(origen, "UnityEngine.XR.ARFoundation.ARRaycastManager, Unity.XR.ARFoundation");
            }

            new GameObject("Mata Guardias").AddComponent<MataGuardias>();
            EditorSceneManager.SaveScene(escena, RutaEscena);

            // Añadir a la build si no está
            List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!lista.Exists(e => e.path == RutaEscena))
            {
                lista.Add(new EditorBuildSettingsScene(RutaEscena, true));
                EditorBuildSettings.scenes = lista.ToArray();
            }

            AssetDatabase.Refresh();
            string mensaje = hayAR
                ? "Escena creada con AR (AR Session + XR Origin).\n\nEn el editor se juega en modo simulación: clic para noquear, G para la granada de gas. En el móvil se usa la cámara."
                : "Escena creada SOLO en modo simulación: no encuentro los menús de AR.\n\n1. Instala AR Foundation y Google ARCore XR Plugin (Package Manager).\n2. Activa ARCore en Project Settings > XR Plug-in Management > Android.\n3. Vuelve a pulsar este menú.";
            EditorUtility.DisplayDialog("Mata Guardias", mensaje, "Entendido");
        }

        static void Anadir(GameObject go, string nombreTipo)
        {
            Type tipo = Type.GetType(nombreTipo);
            if (tipo == null)
            {
                Debug.LogWarning("Mata Guardias: no encuentro " + nombreTipo);
                return;
            }
            if (go.GetComponent(tipo) == null) go.AddComponent(tipo);
        }
    }
}

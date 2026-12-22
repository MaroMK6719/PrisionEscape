using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Platybytes.Drones.EditorTools
{
    // Menú del editor: "Platybytes > Peta Drones > Crear escena".
    // Crea la escena del minijuego (solo hace falta un objeto con el componente PetaDrones: lo demás se crea por código)
    // y la añade a la lista de escenas de la build, sin quitar las de los demás.
    public static class PetaDronesSetup
    {
        public const string RutaEscena = "Assets/Platybytes/PetaDrones/Escena/PetaDrones.unity";

        [MenuItem("Platybytes/Peta Drones/Crear escena")]
        static void CrearEscena()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(RutaEscena))
            {
                if (!EditorUtility.DisplayDialog("Peta Drones", "La escena ya existe. ¿Quieres borrarla y crearla de nuevo?", "Sí, crearla de nuevo", "Cancelar")) return;
                AssetDatabase.DeleteAsset(RutaEscena);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Peta Drones").AddComponent<PetaDrones>();
            EditorSceneManager.SaveScene(escena, RutaEscena);

            List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!lista.Exists(e => e.path == RutaEscena))
            {
                lista.Add(new EditorBuildSettingsScene(RutaEscena, true));
                EditorBuildSettings.scenes = lista.ToArray();
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Peta Drones",
                "Escena creada.\n\nEn el ordenador se mira moviendo el ratón y se revienta un dron manteniendo la mirilla encima 0,7 segundos.\nEn el móvil se usa el giroscopio dentro del visor.",
                "Entendido");
        }
    }
}

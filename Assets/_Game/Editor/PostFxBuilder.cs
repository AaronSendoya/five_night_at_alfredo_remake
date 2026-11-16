using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Postprocesado de la escena de juego (sin Bloom):
    /// - "Ambiente": viñeta sutil y corrección de color leve (más contraste, algo menos de saturación, tono frío).
    /// - "Vision nocturna": blanco y negro con contraste, grano y viñeta más marcada. Su volumen arranca con
    ///   peso 0 y LightingController lo activa solo con el monitor abierto y sin luz en el edificio.
    /// La interfaz (Canvas en Screen Space Overlay) no se ve afectada.
    /// Los perfiles se guardan en Generated/PostFx y se reutilizan en cada construcción (no se borran).
    /// </summary>
    static class PostFxBuilder
    {
        const string Folder = "PostFx";
        static string Dir => BuilderUtil.GeneratedRoot + Folder + "/";

        public static Volume Build(out Volume nightVision)
        {
            if (!AssetDatabase.IsValidFolder(Dir.TrimEnd('/')))
                AssetDatabase.CreateFolder(BuilderUtil.GeneratedRoot.TrimEnd('/'), Folder);

            var ambient = Profile("Ambiente.asset");
            var vig = Get<Vignette>(ambient);
            vig.color.Override(Color.black);
            vig.center.Override(new Vector2(0.5f, 0.5f));
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            vig.rounded.Override(false);
            var grade = Get<ColorAdjustments>(ambient);
            grade.postExposure.Override(0f);
            grade.contrast.Override(10f);
            grade.saturation.Override(-12f);
            grade.colorFilter.Override(new Color(0.96f, 0.98f, 1f));

            var night = Profile("VisionNocturna.asset");
            var nGrade = Get<ColorAdjustments>(night);
            nGrade.postExposure.Override(0.3f);
            nGrade.contrast.Override(30f);
            nGrade.saturation.Override(-100f);
            nGrade.colorFilter.Override(new Color(0.94f, 1f, 0.95f));
            var nVig = Get<Vignette>(night);
            nVig.color.Override(Color.black);
            nVig.center.Override(new Vector2(0.5f, 0.5f));
            nVig.intensity.Override(0.45f);
            nVig.smoothness.Override(0.5f);
            nVig.rounded.Override(false);
            var grain = Get<FilmGrain>(night);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.45f);
            grain.response.Override(0.6f);
            AssetDatabase.SaveAssets();

            var root = new GameObject("Postprocesado");
            var baseVol = NewVolume("Ambiente", root.transform, ambient, 0f, 1f);
            nightVision = NewVolume("Vision nocturna", root.transform, night, 10f, 0f);
            return baseVol;
        }

        static Volume NewVolume(string name, Transform parent, VolumeProfile profile, float priority, float weight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = priority;
            v.weight = weight;
            v.sharedProfile = profile;
            return v;
        }

        static VolumeProfile Profile(string file)
        {
            string path = Dir + file;
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            return p;
        }

        static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var c))
            {
                c = profile.Add<T>(false);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            c.active = true;
            EditorUtility.SetDirty(c);
            EditorUtility.SetDirty(profile);
            return c;
        }
    }
}

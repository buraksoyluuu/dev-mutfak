#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace DevMutfak.EditorTools
{
    /// <summary>Oyunu çocuklar da oynar: reklam kimliği (AD_ID) izni birleşik manifestten silinir, Firebase reklam sinyalleri kapanır.</summary>
    public sealed class AndroidManifestPatch : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) { Debug.LogWarning("[DM] manifest yok: " + file); return; }
            var xml = File.ReadAllText(file);
            // Çocuklara yönelik uygulama: reklam kimliği (AD_ID) izni kaldırılır (Play Aileler politikası). Reklam SDK'sı ekler, birleştirmede silinir.
            if (!xml.Contains("permission.AD_ID"))
            {
                if (!xml.Contains("xmlns:tools")) xml = xml.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
                int m = xml.IndexOf("<application", System.StringComparison.Ordinal);
                if (m > 0) xml = xml.Insert(m, "  <uses-permission android:name=\"com.google.android.gms.permission.AD_ID\" tools:node=\"remove\" />\n  <uses-permission android:name=\"android.permission.ACCESS_ADSERVICES_AD_ID\" tools:node=\"remove\" />\n  <uses-permission android:name=\"android.permission.ACCESS_ADSERVICES_TOPICS\" tools:node=\"remove\" />\n");
                File.WriteAllText(file, xml);
                Debug.Log("[DM] AD_ID izni kaldırma kuralı eklendi");
            }
            // Firebase Analytics çocuk ayarları: reklam kimliği toplanmaz, reklam kişiselleştirme sinyali kapalı.
            if (!xml.Contains("google_analytics_adid_collection_enabled") && xml.Contains("</application>"))
            {
                const string meta = "    <meta-data android:name=\"firebase_analytics_collection_enabled\" android:value=\"false\" />\n" + // yaş sorulmadan istatistik başlamaz
                                    "    <meta-data android:name=\"google_analytics_adid_collection_enabled\" android:value=\"false\" />\n" +
                                    "    <meta-data android:name=\"google_analytics_default_allow_ad_personalization_signals\" android:value=\"false\" />\n" +
                                    "    <meta-data android:name=\"google_analytics_ssaid_collection_enabled\" android:value=\"false\" />\n";
                xml = xml.Replace("</application>", meta + "  </application>");
                File.WriteAllText(file, xml);
                Debug.Log("[DM] Firebase çocuk ayarları eklendi");
            }
        }
    }
}
#endif

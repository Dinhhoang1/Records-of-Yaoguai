using UnityEngine;
using UnityEditor;
using System.Text;

public static class InspectCombatSfxClips
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var path in new[] { "Assets/Sound/sfxcombat.WAV", "Assets/Sound/sfxcbrage.WAV" })
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) { sb.AppendLine($"{path}: NULL"); continue; }
            sb.AppendLine($"{path}: length={clip.length:F3}s, samples={clip.samples}, ch={clip.channels}, freq={clip.frequency}");
            float[] data = new float[clip.samples * clip.channels];
            if (clip.GetData(data, 0))
            {
                int bucketCount = 24;
                int step = Mathf.Max(1, data.Length / bucketCount);
                sb.Append("  RMS profile (per ~" + (clip.length / bucketCount).ToString("F2") + "s): ");
                for (int b = 0; b < bucketCount; b++)
                {
                    float sumSq = 0f;
                    int start = b * step;
                    int end = Mathf.Min(data.Length, start + step);
                    for (int k = start; k < end; k++) sumSq += data[k] * data[k];
                    float rms = Mathf.Sqrt(sumSq / Mathf.Max(1, end - start));
                    sb.Append($"{(b * clip.length / bucketCount):F2}s:{rms:F2} ");
                }
                sb.AppendLine();
            }
        }
        return sb.ToString();
    }
}

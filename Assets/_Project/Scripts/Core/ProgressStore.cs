using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShapeSort.Core
{
    /// <summary>Snapshot of the task saved between app sessions.</summary>
    [Serializable]
    public class ProgressData
    {
        public List<ShapeType> placedShapes = new List<ShapeType>();
        public float elapsedSeconds;
        public bool completed;
    }

    /// <summary>
    /// Local progress persistence (bonus feature). Uses PlayerPrefs, which on Quest is a small
    /// XML file in the app's private storage, so progress survives app restarts.
    /// </summary>
    public static class ProgressStore
    {
        private const string Key = "ShapeSort.Progress.v1";

        public static void Save(ProgressData data)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static bool TryLoad(out ProgressData data)
        {
            data = null;
            if (!PlayerPrefs.HasKey(Key))
            {
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<ProgressData>(PlayerPrefs.GetString(Key));
            }
            catch (ArgumentException)
            {
                data = null;
            }

            return data != null;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}

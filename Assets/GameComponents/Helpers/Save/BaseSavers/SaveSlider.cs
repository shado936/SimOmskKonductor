using System;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlider : MonoBehaviour, ISaved
{
    [field: SerializeField] public int PriorityLoadSave { get; protected set; } = 999;
    [field: SerializeField] public string SaveUniqueKey { get; private set; } = "SaveSlider";

    [SerializeField] private Slider slider;

    public event Action Event_SaveDataChanged;

    [Serializable]
    private class SavedData
    {
        public float Value;
        public SavedData(float value) => Value = value;
    }

    private void Start()
    {
        if (slider != null)
        {
            slider.onValueChanged.AddListener(ValueChanget);
        }
    }

    private void OnDestroy()
    {
        if (slider != null)
        {
            slider.onValueChanged.RemoveListener(ValueChanget);
        }
    }

    public void ValueChanget(float value)
    {
        Event_SaveDataChanged?.Invoke();
    }

    public string SaveData()
    {
        float valueToSave = slider.value;
        return JsonUtility.ToJson(new SavedData(valueToSave));
    }

    public void LoadData(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return; 
        }

        SavedData data = JsonUtility.FromJson<SavedData>(json);

        slider.onValueChanged.RemoveListener(ValueChanget);
        slider.value = data.Value;
        slider.onValueChanged?.Invoke(slider.value);
        slider.onValueChanged.AddListener(ValueChanget);
    }
}
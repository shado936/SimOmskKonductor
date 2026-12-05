// SaveController.cs
using NaughtyAttributes;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

#if YandexGamesPlatform_yg
using YG;
#endif

#if YandexGamesPlatform_yg
namespace YG
{
    public partial class SavesYG
    {
        public SaveController.SaveFileData saveData;
    }
}
#endif

public class SaveController : MonoBehaviour, ILoaded
{
    [field: SerializeField] public int PriorityLoad { get; protected set; } = 999;
#if UNITY_EDITOR
    [field: SerializeField] public bool FindToStart { get; protected set; } = true;
#endif
    public static SaveController Instance { get; private set; }

    [SerializeField] private string saveFileName = "game_save.json";
    [SerializeField] private string backupFileName = "game_save_backup.json";
    [SerializeField] private bool saveOnApplicationPause = true;
    [SerializeField] private bool saveOnApplicationQuit = true;

    [Header("Автосохранение по изменению")]
    [SerializeField] private int minChangesToSave = 5;
    [SerializeField] private int maxChangesToSave = 20;
    [SerializeField] private float saveDelayAfterChanges = 1f;
    [SerializeField] private float maxIdleTimeBeforeSave = 15f;

    [Header("Ограничение частоты сохранений")]
    [SerializeField] private int maxSavesPerMinute = 10;
    [SerializeField] private float minSaveInterval = 12f;

    [Header("Загрузка и отказоустойчивость")]
    [SerializeField] private int maxLoadRetries = 3;
    [SerializeField] private float loadRetryDelay = 0.5f;
    [SerializeField] private int minComponentsForValidSave = 1;
    [SerializeField] private bool crashOnLoadError = true;

    [SerializeField] private MonoBehaviour[] allSaveComponents;

    private Dictionary<string, ISaved> savedObjectsDict = new Dictionary<string, ISaved>();
    private int changeCounter = 0;
    private HashSet<string> changedKeys = new HashSet<string>();

    private Coroutine saveDelayCoroutine = null;
    private Coroutine idleSaveCoroutine = null;

    // Rate limit
    private Queue<float> saveTimestamps = new Queue<float>();
    private bool isSavePending = false;
    private Coroutine pendingSaveCoroutine = null;

    private bool isLoading = false;
    private bool loadCompletedSuccessfully = false;
    private int currentLoadRetry = 0;
    private bool isFirstLaunch = false;

    private bool hasLoadErrors = false;
    private List<string> failedComponentsOnLoad = new List<string>();
    private List<string> successComponentsOnLoad = new List<string>();

    private bool isYGDataLoaded = false;

    public void Load()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

#if YandexGamesPlatform_yg
        YG2.onGetSDKData += OnYGDataLoaded;
        if (YG2.saves != null)
        {
            isYGDataLoaded = true;
            Debug.Log("Данные Яндекс Игр уже доступны при подписке");
        }
#endif
    }

    public void LastLoad()
    {
#if UNITY_EDITOR
        if (FindToStart)
        {
            int count = allSaveComponents?.Length ?? 0;
            FindAllSavedComponents();
            if (count != allSaveComponents.Length)
            {
                Debug.LogError("Загружены не все SaveComponents");
            }
        }
#endif
        LoadAllSaveComponents();

        if (savedObjectsDict.Count == 0)
        {
            string error = "Нет сохраняемых компонентов! Загрузка невозможна.";
            Debug.LogError(error);
            CrashGame(error);
            return;
        }

#if YandexGamesPlatform_yg
        StartCoroutine(WaitForYGDataCoroutine());
#else
        LoadAllSafe();
        SubscribeToAllEvents();
#endif
    }

#if YandexGamesPlatform_yg
    private void OnYGDataLoaded()
    {
        isYGDataLoaded = true;
        Debug.Log("Данные от Яндекс Игр получены (onGetSDKData)");
    }

    private IEnumerator WaitForYGDataCoroutine()
    {
        float timeout = 5f;
        float elapsed = 0f;
        float checkInterval = 0.1f;

        Debug.Log("Ожидание загрузки данных от Яндекс Игр...");

        while (!isYGDataLoaded && elapsed < timeout)
        {
            yield return new WaitForSecondsRealtime(checkInterval);
            elapsed += checkInterval;
        }

        if (isYGDataLoaded)
        {
            Debug.Log($"Данные от Яндекс Игр получены через {elapsed:F1} сек.");
        }
        else
        {
            Debug.LogWarning($"Не удалось дождаться данных от Яндекс Игр за {timeout} сек. Используем значения по умолчанию.");
        }

        if (isYGDataLoaded && YG2.saves != null)
        {
            DebugSavesState();
            if (!IsCloudDataValid())
            {
                Debug.LogWarning("Облачные данные повреждены! Сбрасываем...");
                ResetCloudSave();
            }
        }

        LoadAllSafe();
        SubscribeToAllEvents();
    }

    private bool IsCloudDataValid()
    {
        try
        {
            if (YG2.saves == null || YG2.saves.saveData == null)
                return false;
            return YG2.saves.saveData.savedItems != null;
        }
        catch
        {
            return false;
        }
    }

    [Button("ResetCloudSave")]
    public void ResetCloudSave()
    {
        if (YG2.saves == null)
        {
            Debug.LogError("YG2.saves is null!");
            return;
        }

        try
        {
            YG2.saves.saveData = new SaveFileData();
            YG2.SaveProgress();
            Debug.Log("✅ Облачное сохранение сброшено (пустой объект)");
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка сброса облачного сохранения: {e.Message}");
        }
    }

    private void DebugSavesState()
    {
        Debug.Log($"=== СОСТОЯНИЕ YG2.saves ===");
        Debug.Log($"YG2.saves is null: {YG2.saves == null}");
        if (YG2.saves != null)
        {
            var data = YG2.saves.saveData;
            if (data != null)
            {
                Debug.Log($"savedItems.Count: {data.savedItems?.Count ?? 0}");
                Debug.Log($"version: {data.version ?? "null"}");
                Debug.Log($"saveDate: {data.saveDate ?? "null"}");
            }
            else
            {
                Debug.Log("saveData is null");
            }
        }
        Debug.Log($"Авторизация: {YG2.player.auth}");
    }
#endif

    private void Start() { }

    private void Update() { }

    private void LoadAllSaveComponents()
    {
        if (allSaveComponents == null || allSaveComponents.Length == 0)
        {
            Debug.LogWarning("Нет сохраняемых компонентов!");
            return;
        }

        savedObjectsDict.Clear();
        foreach (var component in allSaveComponents.OfType<ISaved>())
        {
            string key = component.SaveUniqueKey;
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogError($"Компонент {component.GetType().Name} имеет пустой ключ!");
                continue;
            }

            if (!savedObjectsDict.ContainsKey(key))
            {
                savedObjectsDict.Add(key, component);
            }
            else
            {
                Debug.LogError($"Дубликат ключа: {key}");
            }
        }

        Debug.Log($"Загружено {savedObjectsDict.Count} сохраняемых компонентов");
    }

    private void SubscribeToAllEvents()
    {
        foreach (var kvp in savedObjectsDict)
        {
            string key = kvp.Key;
            ISaved saved = kvp.Value;
            saved.Event_SaveDataChanged += () => OnSavedObjectValueChanged(key);
        }
    }

    // ============================== ЛОГИКА ИЗМЕНЕНИЙ ==============================
    private void OnSavedObjectValueChanged(string key)
    {
        if (!loadCompletedSuccessfully || hasLoadErrors) return;

        if (changedKeys.Contains(key))
            return;

        if (changeCounter == 0 && idleSaveCoroutine == null)
        {
            idleSaveCoroutine = StartCoroutine(IdleSaveCoroutine());
        }

        changedKeys.Add(key);
        changeCounter++;

        if (changeCounter >= maxChangesToSave)
        {
            Debug.Log($"Достигнут максимум уникальных изменений ({maxChangesToSave}), выполняем сохранение с учётом лимитов");
            SaveAllSafe(force: false); // <--- ИСПРАВЛЕНО (было ForceSave)
            return;
        }

        if (changeCounter >= minChangesToSave)
        {
            if (idleSaveCoroutine != null)
            {
                StopCoroutine(idleSaveCoroutine);
                idleSaveCoroutine = null;
            }

            if (saveDelayCoroutine != null)
                StopCoroutine(saveDelayCoroutine);
            saveDelayCoroutine = StartCoroutine(DelayedSaveCoroutine());
        }
    }

    private IEnumerator IdleSaveCoroutine()
    {
        yield return new WaitForSecondsRealtime(maxIdleTimeBeforeSave);

        if (changeCounter > 0 && changeCounter < minChangesToSave)
        {
            Debug.Log($"Не набрано {minChangesToSave} изменений за {maxIdleTimeBeforeSave} сек. Сохраняем с учётом лимитов.");
            SaveAllSafe(force: false); // <--- ИСПРАВЛЕНО (было ForceSave)
        }
        idleSaveCoroutine = null;
    }

    private IEnumerator DelayedSaveCoroutine()
    {
        yield return new WaitForSecondsRealtime(saveDelayAfterChanges);
        SaveAllSafe(force: false); // <--- ИСПРАВЛЕНО (было ForceSave)
        saveDelayCoroutine = null;
    }

    // ============================== RATE LIMIT ==============================
    private void ClearOldTimestamps()
    {
        float now = Time.time;
        while (saveTimestamps.Count > 0 && now - saveTimestamps.Peek() > 60f)
            saveTimestamps.Dequeue();
    }

    private bool CanSaveNow(out float delay)
    {
        delay = 0f;
        ClearOldTimestamps();

        if (saveTimestamps.Count >= maxSavesPerMinute)
        {
            float oldest = saveTimestamps.Peek();
            float timeUntilFree = (oldest + 60f) - Time.time;
            if (timeUntilFree > delay)
                delay = timeUntilFree;
        }

        if (saveTimestamps.Count > 0)
        {
            float last = saveTimestamps.Last();
            float timeSinceLast = Time.time - last;
            if (timeSinceLast < minSaveInterval)
            {
                float needWait = minSaveInterval - timeSinceLast;
                if (needWait > delay)
                    delay = needWait;
            }
        }

        return delay <= 0f;
    }

    private void ScheduleDelayedSave(float delay)
    {
        if (isSavePending) return;
        isSavePending = true;
        if (pendingSaveCoroutine != null)
            StopCoroutine(pendingSaveCoroutine);
        pendingSaveCoroutine = StartCoroutine(DelayedSaveRoutine(delay));
    }

    private IEnumerator DelayedSaveRoutine(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        isSavePending = false;
        pendingSaveCoroutine = null;
        // Повторная попытка сохранения (без force)
        SaveAllSafe(force: false);
    }

    // ============================== ОСНОВНОЙ МЕТОД СОХРАНЕНИЯ ==============================
    public void SaveAllSafe(bool force = false)
    {
        if (hasLoadErrors)
        {
            Debug.LogError("СОХРАНЕНИЕ ЗАБЛОКИРОВАНО: Были ошибки при загрузке данных.");
            return;
        }

        if (isLoading)
        {
            Debug.LogWarning("Попытка сохранения во время загрузки - игнорируется");
            return;
        }

        if (!loadCompletedSuccessfully && !isFirstLaunch)
        {
            Debug.LogWarning("Загрузка не завершена успешно - сохранение запрещено");
            return;
        }

        if (savedObjectsDict.Count == 0)
        {
            Debug.LogError("Нет компонентов для сохранения!");
            return;
        }

        // Rate limit
        if (!force)
        {
            if (isSavePending)
            {
                Debug.Log("Сохранение уже запланировано, пропускаем");
                return;
            }

            float delay;
            if (!CanSaveNow(out delay))
            {
                Debug.Log($"Сохранение ограничено (макс. {maxSavesPerMinute} в минуту, интервал {minSaveInterval} сек). Планируем через {delay:F1} сек.");
                ScheduleDelayedSave(delay);
                return;
            }
        }
        else
        {
            // Принудительное сохранение – отменяем все отложенные задачи
            if (isSavePending)
            {
                if (pendingSaveCoroutine != null)
                    StopCoroutine(pendingSaveCoroutine);
                pendingSaveCoroutine = null;
                isSavePending = false;
            }
        }

        // --- Сбор данных ---
        var saveData = new SaveFileData();
        int successCount = 0;
        int failCount = 0;
        List<string> failedSaveKeys = new List<string>();

        foreach (var savedObj in savedObjectsDict.Values)
        {
            try
            {
                string key = savedObj.SaveUniqueKey;
                string jsonData = savedObj.SaveData();

                if (string.IsNullOrEmpty(key))
                {
                    Debug.LogError($"Компонент {savedObj.GetType().Name} имеет пустой ключ!");
                    failCount++;
                    failedSaveKeys.Add(savedObj.GetType().Name);
                    continue;
                }

                saveData.savedItems.Add(new SavedItemData { key = key, jsonData = jsonData });
                successCount++;
            }
            catch (Exception e)
            {
                failCount++;
                failedSaveKeys.Add(savedObj.SaveUniqueKey);
                Debug.LogError($"Ошибка сохранения {savedObj.SaveUniqueKey}: {e.Message}");
            }
        }

        if (successCount == 0)
        {
            Debug.LogError("Не удалось сохранить ни одного компонента!");
            return;
        }

        if (failCount > 0)
        {
            Debug.LogError($"Ошибка при сохранении {failCount} компонентов: {string.Join(", ", failedSaveKeys)}");
        }

        Debug.Log($"Сохранено компонентов: успешно - {successCount}, ошибок - {failCount}");

#if YandexGamesPlatform_yg
        bool isAuthorized = YG2.player.auth;
        bool useCloud = isAuthorized && YG2.saves != null;

        if (useCloud)
        {
            try
            {
                YG2.saves.saveData = saveData;
                YG2.SaveProgress();
                Debug.Log("✅ Данные сохранены в облако Яндекс Игр");
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка сохранения в облако: {e.Message}");
                SaveToLocalFile(JsonUtility.ToJson(saveData));
            }
        }
        else
        {
            Debug.Log($"Сохраняем локально. Авторизация: {isAuthorized}");
            SaveToLocalFile(JsonUtility.ToJson(saveData));
        }
#else
        SaveToLocalFile(JsonUtility.ToJson(saveData));
#endif

        // После успешного сохранения – обновляем метки времени и сбрасываем счётчики
        if (successCount > 0)
        {
            saveTimestamps.Enqueue(Time.time);
            ClearOldTimestamps();
            ResetChangeCounter();
        }
    }

    private void SaveToLocalFile(string jsonData)
    {
        string fullPath = Path.Combine(Application.persistentDataPath, saveFileName);
        string tempPath = fullPath + ".tmp";

        try
        {
            File.WriteAllText(tempPath, jsonData);

            if (File.Exists(fullPath))
                File.Delete(fullPath);

            File.Move(tempPath, fullPath);

            if (loadCompletedSuccessfully && !hasLoadErrors)
            {
                CreateBackup();
            }

            Debug.Log($"✅ Данные сохранены локально: {fullPath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка записи файла сохранения: {e.Message}");
        }
    }

    // ============================== ДРУГИЕ МЕТОДЫ ==============================
    [Obsolete("Используйте SaveAllSafe() для надежного сохранения")]
    public void SaveAll() => SaveAllSafe(force: false);

    [Obsolete("Используйте LoadAllSafe() для надежной загрузки")]
    public void LoadAll() => LoadAllSafe();

    // Принудительное сохранение – игнорирует лимиты (для выхода, паузы, ручного вызова)
    public void ForceSave()
    {
        if (hasLoadErrors)
        {
            Debug.LogError("ForceSave отклонен: обнаружены ошибки загрузки");
            return;
        }

        if (!loadCompletedSuccessfully && !isFirstLaunch)
        {
            Debug.LogWarning("ForceSave отклонен: загрузка не завершена успешно");
            return;
        }

        SaveAllSafe(force: true);
    }

    public bool CanSave()
    {
        return loadCompletedSuccessfully && !hasLoadErrors && !isLoading;
    }

    public string GetLoadErrorsInfo()
    {
        if (!hasLoadErrors) return "Ошибок загрузки нет";
        return $"Ошибки при загрузке компонентов: {string.Join(", ", failedComponentsOnLoad)}";
    }

    [Button("DeleteAllSaves")]
    public void DeleteAllSaves()
    {
        string fullPath = Path.Combine(Application.persistentDataPath, saveFileName);
        string tempPath = fullPath + ".tmp";
        string backupPath = Path.Combine(Application.persistentDataPath, backupFileName);

        string[] errorReports = Directory.GetFiles(Application.persistentDataPath, "crash_report_*.txt");
        foreach (var report in errorReports)
        {
            try { File.Delete(report); } catch { }
        }

        if (File.Exists(fullPath)) File.Delete(fullPath);
        if (File.Exists(tempPath)) File.Delete(tempPath);
        if (File.Exists(backupPath)) File.Delete(backupPath);

        Debug.Log("Все сохранения и отчеты об ошибках удалены");

#if YandexGamesPlatform_yg
        if (YG2.saves != null)
        {
            ResetCloudSave();
        }
#endif

        loadCompletedSuccessfully = true;
        isFirstLaunch = true;
        hasLoadErrors = false;
        failedComponentsOnLoad.Clear();
        successComponentsOnLoad.Clear();
        ResetChangeCounter();

        InitializeDefaultValues();
        SaveAllSafe(force: true);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (saveOnApplicationPause && pauseStatus && loadCompletedSuccessfully && !hasLoadErrors)
        {
            ForceSave(); // принудительно, игнорируя лимиты
        }
    }

    private void OnApplicationQuit()
    {
        if (saveOnApplicationQuit && loadCompletedSuccessfully && !hasLoadErrors)
        {
            ForceSave();
        }
    }

    private void ResetChangeCounter()
    {
        changeCounter = 0;
        changedKeys.Clear();

        if (saveDelayCoroutine != null)
        {
            StopCoroutine(saveDelayCoroutine);
            saveDelayCoroutine = null;
        }
        if (idleSaveCoroutine != null)
        {
            StopCoroutine(idleSaveCoroutine);
            idleSaveCoroutine = null;
        }
    }

    // ============================== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ (загрузка, бэкапы, диагностика) ==============================
    private bool IsSaveFileValid()
    {
        string fullPath = Path.Combine(Application.persistentDataPath, saveFileName);

        if (!File.Exists(fullPath))
            return false;

        try
        {
            string fileContent = File.ReadAllText(fullPath);
            if (string.IsNullOrWhiteSpace(fileContent))
                return false;

            var saveData = JsonUtility.FromJson<SaveFileData>(fileContent);

            if (saveData?.savedItems == null || saveData.savedItems.Count == 0)
                return false;

            if (saveData.savedItems.Count < minComponentsForValidSave)
            {
                Debug.LogWarning($"Файл сохранения содержит {saveData.savedItems.Count} записей, ожидалось минимум {minComponentsForValidSave}");
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private void CrashGame(string errorMessage)
    {
        string fullErrorMessage = $"[SAVE SYSTEM CRITICAL ERROR] {errorMessage}\n" +
                                 $"Время: {DateTime.Now}\n" +
                                 $"Успешно загружено компонентов: {successComponentsOnLoad.Count}\n" +
                                 $"Ошибок загрузки: {failedComponentsOnLoad.Count}\n" +
                                 $"Проблемные компоненты: {string.Join(", ", failedComponentsOnLoad)}\n" +
                                 $"Игра будет остановлена для предотвращения потери данных сохранения.";

        SaveErrorReport(fullErrorMessage);
        Debug.LogError(fullErrorMessage);

#if UNITY_EDITOR
        EditorUtility.DisplayDialog("КРИТИЧЕСКАЯ ОШИБКА СИСТЕМЫ СОХРАНЕНИЯ",
            fullErrorMessage + "\n\nИгра будет остановлена.", "OK");

        if (Application.isPlaying)
        {
            EditorApplication.isPlaying = false;
        }
#else
        throw new Exception(fullErrorMessage);
#endif
    }

    private void LoadAllSafe()
    {
        if (isLoading)
        {
            Debug.LogWarning("Загрузка уже выполняется");
            return;
        }

        if (savedObjectsDict.Count == 0)
        {
            CrashGame("Нет компонентов для загрузки!");
            return;
        }

        isLoading = true;

        hasLoadErrors = false;
        failedComponentsOnLoad.Clear();
        successComponentsOnLoad.Clear();

        Dictionary<string, string> loadedData = new Dictionary<string, string>();

#if YandexGamesPlatform_yg
        bool isAuthorized = YG2.player.auth;
        bool useCloud = isAuthorized && isYGDataLoaded && YG2.saves != null;

        if (useCloud)
        {
            try
            {
                var cloudData = YG2.saves.saveData;
                Debug.Log($"Загрузка облачных данных. Авторизация: {isAuthorized}, Объект null: {cloudData == null}");

                if (cloudData != null && cloudData.savedItems != null)
                {
                    foreach (var item in cloudData.savedItems)
                    {
                        if (!string.IsNullOrEmpty(item.key))
                        {
                            loadedData[item.key] = item.jsonData;
                        }
                    }
                    Debug.Log($"Загружено {loadedData.Count} записей из облака Яндекс Игр");
                }
                else
                {
                    Debug.Log("Нет данных в облаке Яндекс Игр (объект null или пуст).");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка чтения данных из YG2.saves: {e.Message}");
                if (currentLoadRetry < maxLoadRetries)
                {
                    currentLoadRetry++;
                    Debug.Log($"Повторная попытка загрузки ({currentLoadRetry}/{maxLoadRetries})...");
                    isLoading = false;
                    Invoke(nameof(LoadAllSafe), loadRetryDelay);
                    return;
                }
                else
                {
                    string error = $"Не удалось загрузить сохранение после {maxLoadRetries} попыток. Ошибка: {e.Message}";
                    CrashGame(error);
                    return;
                }
            }
        }
        else
        {
            Debug.Log($"Используем локальное сохранение. Авторизация: {isAuthorized}, Данные загружены: {isYGDataLoaded}");
            LoadFromLocalFile(loadedData);
        }
#else
        LoadFromLocalFile(loadedData);
#endif

        if (loadedData.Count == 0)
        {
            Debug.Log("Нет сохранённых данных. Инициализация значений по умолчанию...");
            InitializeDefaultValues();
            loadCompletedSuccessfully = true;
            hasLoadErrors = false;
            isLoading = false;
            isFirstLaunch = true;
            ResetChangeCounter();
            return;
        }

        var sortedObjects = savedObjectsDict
            .OrderBy(kvp => kvp.Value.PriorityLoadSave)
            .ToList();

        foreach (var kvp in sortedObjects)
        {
            string key = kvp.Key;
            ISaved savedObj = kvp.Value;

            try
            {
                string dataToLoad = loadedData.ContainsKey(key) ? loadedData[key] : "";
                savedObj.LoadData(dataToLoad);
                successComponentsOnLoad.Add(key);

                if (!loadedData.ContainsKey(key))
                {
                    Debug.Log($"Компонент {key} инициализирован значениями по умолчанию");
                }
            }
            catch (Exception loadEx)
            {
                failedComponentsOnLoad.Add(key);
                Debug.LogError($"Ошибка загрузки {key}: {loadEx.Message}");
            }
        }

        loadCompletedSuccessfully = successComponentsOnLoad.Count > 0;
        hasLoadErrors = failedComponentsOnLoad.Count > 0;

        if (hasLoadErrors)
        {
            float successPercent = (float)successComponentsOnLoad.Count / savedObjectsDict.Count * 100f;

            string errorMessage = $"Обнаружены ошибки при загрузке сохранения!\n" +
                                 $"Успешно загружено: {successComponentsOnLoad.Count} из {savedObjectsDict.Count} компонентов ({successPercent:F1}%)\n" +
                                 $"Ошибок при загрузке: {failedComponentsOnLoad.Count}\n" +
                                 $"Проблемные компоненты: {string.Join(", ", failedComponentsOnLoad)}\n\n" +
                                 $"Это может привести к потере игрового прогресса.\n" +
                                 $"Загрузка остановлена для предотвращения повреждения сохранения.";

            if (crashOnLoadError)
            {
                CrashGame(errorMessage);
            }
            else
            {
                Debug.LogError(errorMessage);
                SaveErrorReport(errorMessage);
            }
            return;
        }

        Debug.Log($"Все {savedObjectsDict.Count} компонентов загружены успешно");

        CreateBackup();

        isLoading = false;
        currentLoadRetry = 0;
        ResetChangeCounter();
    }

    private void LoadFromLocalFile(Dictionary<string, string> loadedData)
    {
        string fullPath = Path.Combine(Application.persistentDataPath, saveFileName);
        bool saveFileExists = File.Exists(fullPath);
        bool isValidSave = saveFileExists && IsSaveFileValid();

        if (!isValidSave)
        {
            if (saveFileExists)
            {
                Debug.LogWarning($"Файл сохранения поврежден или пуст. Проверяем резервную копию...");

                if (TryRestoreFromBackup())
                {
                    isValidSave = IsSaveFileValid();

                    if (isValidSave)
                    {
                        Debug.Log("Резервная копия валидна, продолжаем загрузку");
                    }
                }
            }

            if (!isValidSave)
            {
                Debug.Log($"Первый запуск или нет валидного сохранения.");
                return;
            }
        }

        try
        {
            string fileContent = File.ReadAllText(fullPath);
            var saveData = JsonUtility.FromJson<SaveFileData>(fileContent);

            if (saveData?.savedItems != null)
            {
                if (!string.IsNullOrEmpty(saveData.version) && saveData.version != "1.0")
                {
                    Debug.LogWarning($"Версия сохранения {saveData.version} не совпадает с текущей 1.0. Выполняется миграция...");
                    MigrateSaveData(saveData);
                }

                foreach (var item in saveData.savedItems)
                {
                    if (!string.IsNullOrEmpty(item.key))
                    {
                        loadedData[item.key] = item.jsonData;
                    }
                }
                Debug.Log($"Загружено {loadedData.Count} записей из файла сохранения");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка чтения файла сохранения: {e.Message}");

            if (currentLoadRetry < maxLoadRetries)
            {
                currentLoadRetry++;
                Debug.Log($"Повторная попытка загрузки ({currentLoadRetry}/{maxLoadRetries})...");
                isLoading = false;
                Invoke(nameof(LoadAllSafe), loadRetryDelay);
            }
            else
            {
                string error = $"Не удалось загрузить сохранение после {maxLoadRetries} попыток. Ошибка: {e.Message}";
                CrashGame(error);
            }
        }
    }

    private void SaveErrorReport(string errorMessage)
    {
        try
        {
            string errorReportPath = Path.Combine(Application.persistentDataPath, $"crash_report_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");
            string fullReport = $"=== КРИТИЧЕСКАЯ ОШИБКА СИСТЕМЫ СОХРАНЕНИЯ ===\n" +
                               $"Время: {DateTime.Now}\n" +
                               $"Версия игры: {Application.version}\n" +
                               $"Unity версия: {Application.unityVersion}\n" +
                               $"Платформа: {Application.platform}\n" +
                               $"\n{errorMessage}\n\n" +
                               $"=== ДЕТАЛИ ОКРУЖЕНИЯ ===\n" +
                               $"Путь к сохранениям: {Application.persistentDataPath}\n" +
                               $"Всего компонентов: {savedObjectsDict.Count}\n" +
                               $"Успешно загружено: {successComponentsOnLoad.Count}\n" +
                               $"Ошибок: {failedComponentsOnLoad.Count}\n" +
                               $"Проблемные компоненты: {string.Join("\n  - ", failedComponentsOnLoad)}\n" +
                               $"\n=== СТЕК ВЫЗОВОВ ===\n{StackTraceUtility.ExtractStackTrace()}";

            File.WriteAllText(errorReportPath, fullReport);
            Debug.Log($"Отчет об ошибке сохранен: {errorReportPath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Не удалось сохранить отчет об ошибке: {e.Message}");
        }
    }

    private void InitializeDefaultValues()
    {
        foreach (var kvp in savedObjectsDict)
        {
            try
            {
                kvp.Value.LoadData("");
                Debug.Log($"Инициализирован компонент {kvp.Key} значениями по умолчанию");
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка инициализации {kvp.Key}: {e.Message}");
            }
        }
    }

    private void MigrateSaveData(SaveFileData data)
    {
        Debug.Log($"Миграция данных с версии {data.version} на 1.0");
        data.version = "1.0";
    }

    private bool TryRestoreFromBackup()
    {
        string backupPath = Path.Combine(Application.persistentDataPath, backupFileName);

        if (!File.Exists(backupPath))
            return false;

        try
        {
            string originalPath = Path.Combine(Application.persistentDataPath, saveFileName);

            if (File.Exists(originalPath))
                File.Delete(originalPath);

            File.Copy(backupPath, originalPath);
            Debug.Log($"Восстановлено из резервной копии: {backupPath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка восстановления из бэкапа: {e.Message}");
            return false;
        }
    }

    private void CreateBackup()
    {
        string originalPath = Path.Combine(Application.persistentDataPath, saveFileName);
        string backupPath = Path.Combine(Application.persistentDataPath, backupFileName);

        if (!File.Exists(originalPath))
            return;

        try
        {
            if (File.Exists(backupPath))
                File.Delete(backupPath);

            File.Copy(originalPath, backupPath);
            Debug.Log("Создана резервная копия сохранения");
        }
        catch (Exception e)
        {
            Debug.LogError($"Ошибка создания бэкапа: {e.Message}");
        }
    }

    // ============================== СЕРИАЛИЗУЕМЫЕ КЛАССЫ ==============================
    [Serializable]
    public class SaveFileData
    {
        public List<SavedItemData> savedItems = new List<SavedItemData>();
        public string version = "1.0";
        public string saveDate = DateTime.Now.ToString();
    }

    [Serializable]
    public class SavedItemData
    {
        public string key;
        public string jsonData;
    }

    public string GetJsonByKey(string uniqueKey)
    {
        if (string.IsNullOrEmpty(uniqueKey))
            return "";

        string fullPath = Path.Combine(Application.persistentDataPath, saveFileName);

        if (!File.Exists(fullPath))
            return "";

        try
        {
            string fileContent = File.ReadAllText(fullPath);
            var saveData = JsonUtility.FromJson<SaveFileData>(fileContent);

            if (saveData?.savedItems == null)
                return "";

            var item = saveData.savedItems.FirstOrDefault(x => x.key == uniqueKey);

            return item != null ? item.jsonData : "";
        }
        catch
        {
            return "";
        }
    }

    // ============================== EDITOR BUTTONS ==============================
    [Button("SortComponentsByPriority")]
    public void SortComponentsByPriority()
    {
        if (allSaveComponents == null || allSaveComponents.Length == 0)
        {
            Debug.LogWarning("Нет компонентов для сортировки");
            return;
        }

        var sorted = allSaveComponents
            .OfType<ISaved>()
            .OrderBy(component => component.PriorityLoadSave)
            .Cast<MonoBehaviour>()
            .ToArray();

        allSaveComponents = sorted;

        Debug.Log($"Компоненты отсортированы по приоритету:");

        for (int i = 0; i < allSaveComponents.Length; i++)
        {
            var saved = allSaveComponents[i] as ISaved;
            Debug.Log($"{i + 1}. {allSaveComponents[i].name} - {allSaveComponents[i].GetType().Name} - Priority: {saved?.PriorityLoadSave}");
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    [Button("FindAllSaveComponentsAndSort")]
    public void FindAllSavedComponents()
    {
        var found = FindObjectsOfType<MonoBehaviour>(true)
            .Where(component => component is ISaved)
            .ToArray();

        allSaveComponents = found;

        Debug.Log($"Найдено: {allSaveComponents.Length} компонентов с ISaved");

        for (int i = 0; i < allSaveComponents.Length; i++)
        {
            var saved = allSaveComponents[i] as ISaved;
            Debug.Log($"{i + 1}. {allSaveComponents[i].name} - Key: {saved?.SaveUniqueKey}, Priority: {saved?.PriorityLoadSave}");
        }
        SortComponentsByPriority();
    }

    [Button("DiagnoseSaveSystem")]
    public void DiagnoseSaveSystem()
    {
        Debug.Log("=== ДИАГНОСТИКА СИСТЕМЫ СОХРАНЕНИЙ ===");

        string fullPath = Path.Combine(Application.persistentDataPath, saveFileName);
        Debug.Log($"Путь к сохранению: {fullPath}");
        Debug.Log($"Файл существует: {File.Exists(fullPath)}");
        Debug.Log($"Файл валиден: {IsSaveFileValid()}");

        if (File.Exists(fullPath))
        {
            try
            {
                string content = File.ReadAllText(fullPath);
                Debug.Log($"Размер файла: {content.Length} байт");
            }
            catch (Exception e)
            {
                Debug.LogError($"Ошибка чтения: {e.Message}");
            }
        }

        Debug.Log($"Загружено компонентов: {savedObjectsDict.Count}");
        Debug.Log($"loadCompletedSuccessfully: {loadCompletedSuccessfully}");
        Debug.Log($"hasLoadErrors: {hasLoadErrors}");
        Debug.Log($"changeCounter: {changeCounter}");
        Debug.Log($"changedKeys.Count: {changedKeys.Count}");
        Debug.Log($"isLoading: {isLoading}");
        Debug.Log($"isFirstLaunch: {isFirstLaunch}");
        Debug.Log($"CanSave(): {CanSave()}");

        ClearOldTimestamps();
        Debug.Log($"Количество сохранений за последнюю минуту: {saveTimestamps.Count}");
        Debug.Log($"Максимум в минуту: {maxSavesPerMinute}, минимальный интервал: {minSaveInterval} сек.");
        Debug.Log($"Ожидается отложенное сохранение: {isSavePending}");

#if YandexGamesPlatform_yg
        Debug.Log($"Авторизация Яндекс: {YG2.player.auth}");
        Debug.Log($"Данные Яндекс загружены: {isYGDataLoaded}");
        DebugSavesState();
#endif

        if (hasLoadErrors)
        {
            Debug.LogError($"Ошибки загрузки: {GetLoadErrorsInfo()}");
        }

        foreach (var kvp in savedObjectsDict)
        {
            Debug.Log($"- {kvp.Key}: Priority={kvp.Value.PriorityLoadSave}");
        }
    }

    [Button("CheckDuplicateKeys")]
    public void CheckDuplicateKeys()
    {
        Debug.Log("=== ПРОВЕРКА ДУБЛИКАТОВ КЛЮЧЕЙ ===");

        var allComponents = FindObjectsOfType<MonoBehaviour>(true)
            .Where(component => component is ISaved)
            .Cast<ISaved>()
            .ToList();

        if (allComponents.Count == 0)
        {
            Debug.Log("ℹ️ Нет компонентов с ISaved в сцене");
            return;
        }

        Debug.Log($"Найдено компонентов: {allComponents.Count}");

        var keyCount = new Dictionary<string, List<ISaved>>();
        var emptyKeys = new List<ISaved>();
        var nullKeys = new List<ISaved>();

        foreach (var component in allComponents)
        {
            string key = component.SaveUniqueKey;
            var mono = component as MonoBehaviour;
            string componentName = mono != null ? $"{mono.name} ({mono.GetType().Name})" : component.GetType().Name;

            if (key == null)
            {
                nullKeys.Add(component);
                Debug.LogError($"❌ NULL КЛЮЧ: {componentName}");
                continue;
            }

            if (string.IsNullOrEmpty(key))
            {
                emptyKeys.Add(component);
                Debug.LogError($"❌ ПУСТОЙ КЛЮЧ: {componentName}");
                continue;
            }

            if (!keyCount.ContainsKey(key))
            {
                keyCount[key] = new List<ISaved>();
            }
            keyCount[key].Add(component);
        }

        if (nullKeys.Count > 0)
        {
            Debug.LogError($"❌ Найдено {nullKeys.Count} компонентов с NULL ключом!");
            foreach (var comp in nullKeys)
            {
                var mono = comp as MonoBehaviour;
                Debug.LogError($"  - {mono?.name ?? "Unknown"} ({comp.GetType().Name})");
            }
        }

        if (emptyKeys.Count > 0)
        {
            Debug.LogError($"❌ Найдено {emptyKeys.Count} компонентов с ПУСТЫМ ключом!");
            foreach (var comp in emptyKeys)
            {
                var mono = comp as MonoBehaviour;
                Debug.LogError($"  - {mono?.name ?? "Unknown"} ({comp.GetType().Name})");
            }
        }

        var duplicates = keyCount.Where(kvp => kvp.Value.Count > 1).ToList();

        if (duplicates.Count > 0)
        {
            Debug.LogError($"❌ Найдено {duplicates.Count} дублирующихся ключей!");

            foreach (var kvp in duplicates)
            {
                Debug.LogError($"=== ДУБЛИКАТ КЛЮЧА: '{kvp.Key}' (встречается {kvp.Value.Count} раз) ===");
                foreach (var component in kvp.Value)
                {
                    var mono = component as MonoBehaviour;
                    string componentInfo = mono != null ? $"{mono.name} ({mono.GetType().Name})" : component.GetType().Name;
                    Debug.LogError($"  - {componentInfo}");
                }
            }

            Debug.LogError($"⚠️ ВСЕГО ДУБЛИКАТОВ: {duplicates.Count} ключей, затрагивает {duplicates.Sum(kvp => kvp.Value.Count)} компонентов");
        }
        else
        {
            Debug.Log($"✅ ДУБЛИКАТОВ НЕТ! Все {keyCount.Count} ключей уникальны.");

            Debug.Log("=== СПИСОК ВСЕХ КЛЮЧЕЙ ===");
            foreach (var kvp in keyCount.OrderBy(k => k.Key))
            {
                var component = kvp.Value.First();
                var mono = component as MonoBehaviour;
                string componentInfo = mono != null ? $"{mono.name} ({mono.GetType().Name})" : component.GetType().Name;
                Debug.Log($"  - '{kvp.Key}' -> {componentInfo}");
            }
        }

        Debug.Log("=== СТАТИСТИКА ===");
        Debug.Log($"Всего компонентов: {allComponents.Count}");
        Debug.Log($"Уникальных ключей: {keyCount.Count}");
        Debug.Log($"Компонентов с NULL ключом: {nullKeys.Count}");
        Debug.Log($"Компонентов с пустым ключом: {emptyKeys.Count}");
        Debug.Log($"Дублирующихся ключей: {duplicates.Count}");

        if (nullKeys.Count > 0 || emptyKeys.Count > 0 || duplicates.Count > 0)
        {
            Debug.LogError("⚠️ ОБНАРУЖЕНЫ ПРОБЛЕМЫ С КЛЮЧАМИ! Исправьте их перед запуском игры.");
        }
        else
        {
            Debug.Log("✅ ВСЕ КЛЮЧИ КОРРЕКТНЫ!");
        }
    }
}
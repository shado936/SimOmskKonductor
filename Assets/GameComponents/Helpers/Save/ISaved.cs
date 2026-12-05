using System;

public interface ISaved
{
    public int PriorityLoadSave { get; }
    string SaveUniqueKey { get;} // Уникальный ключ объекта
    string SaveData(); // Возвращает JSON строку
    void LoadData(string json); // Принимает JSON строку для загрузки
    event Action Event_SaveDataChanged; // Событие изменения данных
}
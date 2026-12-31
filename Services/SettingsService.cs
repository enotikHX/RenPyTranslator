using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using RenPyTranslator.Data;
using RenPyTranslator.Data.Entities.Global;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace RenPyTranslator.Services;

public static class SettingsService
{
    private static readonly PropertyInfo[] SerializableProperties = typeof(AppSettings)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.CanRead && p.CanWrite && p.PropertyType != typeof(FontFamily))
        .ToArray();

    public static async Task LoadAsync()
    {
        await using var db = DbContextFactory.CreateGlobalContext();
        var dict = await db.AppSettings
            .AsNoTracking()
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        var instance = AppSettings.Instance;

        foreach (var prop in SerializableProperties)
        {
            if (!dict.TryGetValue(prop.Name, out var rawValue))
            {
                continue;
            }

            try
            {
                object? converted = prop.PropertyType.IsEnum
                    ? Enum.Parse(prop.PropertyType, rawValue)
                    : Convert.ChangeType(rawValue, prop.PropertyType, CultureInfo.InvariantCulture);

                prop.SetValue(instance, converted);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SettingsService] Не удалось прочитать настройку '{prop.Name}' ('{rawValue}'): {ex.Message}");
            }
        }
    }

    public static async Task SaveAsync()
    {
        await using var db = DbContextFactory.CreateGlobalContext();
        var existing = await db.AppSettings.ToDictionaryAsync(s => s.Key);

        var instance = AppSettings.Instance;

        foreach (var prop in SerializableProperties)
        {
            object? val = prop.GetValue(instance);
            string strVal = val is Enum e
                ? Convert.ToInt32(e).ToString(CultureInfo.InvariantCulture)
                : Convert.ToString(val, CultureInfo.InvariantCulture) ?? string.Empty;

            if (existing.TryGetValue(prop.Name, out var entity))
            {
                entity.Value = strVal;
            }
            else
            {
                db.AppSettings.Add(new AppSettingEntity
                {
                    Key = prop.Name,
                    Value = strVal
                });
            }
        }

        await db.SaveChangesAsync();
    }
}

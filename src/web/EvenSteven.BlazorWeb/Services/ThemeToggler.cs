using Microsoft.JSInterop;

namespace EvenSteven.BlazorWeb.Services
{
    public class ThemeToggler(LocalStorageService localStorage, IJSRuntime jsRuntime)
    {
        private const string ThemeColorTag = "color-theme";
        private const string LightColorThemeTag = "light";
        private const string DarkColorThemeTag = "dark";

        public event Action? OnThemeChanged;

        public async Task ToggleThemeAsync()
        {
            string currentValue = await GetCurrentThemeAsync();

            // If no value stored, then used default light theme and need switch it to dark
            string newValue = currentValue switch
            {
                LightColorThemeTag => DarkColorThemeTag,
                _ => LightColorThemeTag
            };

            await localStorage.SetItem(ThemeColorTag, newValue);
            await jsRuntime.InvokeVoidAsync("ThemeActions.applyTheme", newValue);

            OnThemeChanged?.Invoke();
        }

        public async Task<string> GetCurrentThemeAsync()
        {
            var storedValue = await localStorage.GetItem(ThemeColorTag);

            return storedValue is DarkColorThemeTag ? DarkColorThemeTag : LightColorThemeTag;
        }
    }
}

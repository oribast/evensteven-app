using Microsoft.JSInterop;

namespace EvenSteven.BlazorWeb.Services
{
    public class LocalStorageService(IJSRuntime jsRuntime)
    {
        public async Task SetItemAsync(string key, string value)
        {
            await jsRuntime.InvokeVoidAsync("LocalStorageActions.setItem", key, value);
        }

        public async Task<string?> GetItemAsync(string key)
        {
            return await jsRuntime.InvokeAsync<string?>("LocalStorageActions.getItem", key);
        }

        public async Task RemoveItemAsync(string key)
        {
            await jsRuntime.InvokeVoidAsync("LocalStorageActions.removeItem", key);
        }

        public async Task ClearDataAsync()
        {
            await jsRuntime.InvokeVoidAsync("LocalStorageActions.clearData");
        }
    }
}

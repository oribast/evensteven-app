using Microsoft.JSInterop;

namespace EvenSteven.BlazorWeb.Services
{
    public class LocalStorageService(IJSRuntime jsRuntime)
    {
        public async Task SetItem(string key, string value)
        {
            await jsRuntime.InvokeVoidAsync("LocalStorageActions.setItem", key, value);
        }

        public async Task<string?> GetItem(string key)
        {
            return await jsRuntime.InvokeAsync<string?>("LocalStorageActions.getItem", key);
        }

        public async Task RemoveItem(string key)
        {
            await jsRuntime.InvokeVoidAsync("LocalStorageActions.removeItem", key);
        }

        public async Task ClearData()
        {
            await jsRuntime.InvokeVoidAsync("LocalStorageActions.clearData");
        }
    }
}

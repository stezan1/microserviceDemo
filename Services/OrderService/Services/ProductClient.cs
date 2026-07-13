using OrderService.Dtos;

namespace OrderService.Services
{
    public class ProductClient
    {
        private readonly HttpClient _httpClient;
        public ProductClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        public async Task<ProductDto?> GetProductByIdAsync(int productId)
        {
            return await _httpClient.GetFromJsonAsync<ProductDto>($"/api/products/{productId}");
        }
        public async Task<bool> ReduceStockAsync(int productId, int quantity)
        {
            var response = await _httpClient.PostAsync(
                $"/api/products/{productId}/reduce-stock?quantity={quantity}",
                null);
            return response.IsSuccessStatusCode;
        }
        public async Task<bool> RestoreStockAsync(int productId,int quantity)
        {
            var response = await _httpClient.PostAsync(
                $"/api/products/{productId}/restore-stock?quantity={quantity}",
                null);
            return response.IsSuccessStatusCode;
        }
    }
}

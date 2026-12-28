using EvenSteven.Shared.FeaturesDTO.Rooms.CreateRoom;

namespace EvenSteven.BlazorWeb.Services.Api;

public class RoomApiClient(ApiHttpClient apiHttpClient)
{
    public Task<ApiResult<CreateRoomResponse>> CreateRoomAsync(
        CreateRoomRequest request,
        CancellationToken cancellationToken = default) =>
        apiHttpClient.PostAsync<CreateRoomRequest, CreateRoomResponse>(
            "api/rooms", request, cancellationToken);
}

using Grid.Application.Interfaces.UserInterfaces;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Grid.Application.Services.UserServices
{

    public class UserService : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private Guid? _chacedUserId;

        public UserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public bool IsAutheticated =>
            _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;


        public Guid UserId
        {
            get
            {
                if (_chacedUserId.HasValue)
                    return _chacedUserId.Value;

                var value = _httpContextAccessor.HttpContext?.User
                    ?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!Guid.TryParse(value, out var userId))
                    throw new InvalidOperationException("User is not authenticated or does not have a valid User ID claim.");
                
                _chacedUserId = userId;
                return userId;
            }
        }
    }
}
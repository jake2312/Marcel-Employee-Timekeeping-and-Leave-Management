using Marcel.Application.Common;

namespace Marcel.Application.Interfaces;

public interface ICurrentUserService
{
    CurrentUserContext GetCurrentUser();
}

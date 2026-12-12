namespace Grid.Application.Interfaces.UserInterfaces
{
    public interface ICurrentUser
    {
        Guid UserId { get; }
        bool IsAutheticated { get; }
    }
}

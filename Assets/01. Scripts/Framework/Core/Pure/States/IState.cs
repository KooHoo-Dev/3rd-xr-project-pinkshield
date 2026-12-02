namespace Core.Pure.States
{
    public interface IState
    {
        void Enter();

        void Exit();
    }

    public interface ITickableState : IState
    {
        void Tick(float deltaTime);
    }
}

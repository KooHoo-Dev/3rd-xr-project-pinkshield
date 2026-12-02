namespace Core.Pure.Persistence
{
    public interface IDataCodec
    {
        string Encode<TData>(TData data) where TData : class;

        TData Decode<TData>(string payload) where TData : class;
    }

    public interface ISaveStorage
    {
        bool TryRead(SaveKey slot, out string content);

        void Write(SaveKey slot, string content);

        void Delete(SaveKey slot);
    }

    public interface ISaveSection
    {
        SaveKey Key { get; }

        string Capture(IDataCodec codec);

        void Restore(string payload, IDataCodec codec);
    }
}

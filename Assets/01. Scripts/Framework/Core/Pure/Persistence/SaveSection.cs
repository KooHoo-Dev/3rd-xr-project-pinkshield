using System;

namespace Core.Pure.Persistence
{
    public sealed class SaveSection<TData> : ISaveSection where TData : class
    {
        private readonly Func<TData> capture;
        private readonly Action<TData> restore;

        public SaveSection(SaveKey key, Func<TData> capture, Action<TData> restore)
        {
            Key = key;
            this.capture = capture;
            this.restore = restore;
        }

        public SaveKey Key { get; }

        public string Capture(IDataCodec codec)
        {
            return codec.Encode(capture());
        }

        public void Restore(string payload, IDataCodec codec)
        {
            restore(codec.Decode<TData>(payload));
        }
    }
}

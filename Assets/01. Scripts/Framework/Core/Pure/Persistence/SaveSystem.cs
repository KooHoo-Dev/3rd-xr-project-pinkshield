using System;
using System.Collections.Generic;

namespace Core.Pure.Persistence
{
    public sealed class SaveSystem
    {
        private readonly Dictionary<SaveKey, ISaveSection> sections = new Dictionary<SaveKey, ISaveSection>();
        private readonly ISaveStorage storage;
        private readonly IDataCodec codec;

        public SaveSystem(ISaveStorage storage, IDataCodec codec)
        {
            this.storage = storage;
            this.codec = codec;
        }

        public SaveSystem Register(ISaveSection section)
        {
            if (sections.ContainsKey(section.Key))
            {
                throw new InvalidOperationException($"Save section {section.Key} is already registered.");
            }

            sections.Add(section.Key, section);
            return this;
        }

        public void Save(SaveKey slot)
        {
            var document = new SaveDocument();
            foreach (var section in sections.Values)
            {
                document.entries.Add(new SaveEntry { key = section.Key.Value, payload = section.Capture(codec) });
            }

            storage.Write(slot, codec.Encode(document));
        }

        public bool Load(SaveKey slot)
        {
            if (!storage.TryRead(slot, out var content))
            {
                return false;
            }

            var document = codec.Decode<SaveDocument>(content);
            foreach (var entry in document.entries)
            {
                if (sections.TryGetValue(new SaveKey(entry.key), out var section))
                {
                    section.Restore(entry.payload, codec);
                }
            }

            return true;
        }

        public void Delete(SaveKey slot)
        {
            storage.Delete(slot);
        }
    }
}

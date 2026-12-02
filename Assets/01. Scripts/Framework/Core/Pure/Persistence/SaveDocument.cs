using System;
using System.Collections.Generic;
using Core.Pure.Data;

namespace Core.Pure.Persistence
{
    [Serializable]
    public sealed class SaveDocument : Dto
    {
        public List<SaveEntry> entries = new List<SaveEntry>();
    }

    [Serializable]
    public sealed class SaveEntry
    {
        public string key = string.Empty;
        public string payload = string.Empty;
    }
}

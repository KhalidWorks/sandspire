using System;
using Sandspire.Contracts;

namespace Sandspire.Content
{
    public sealed class ContentLoader : IContentLoader
    {
        public ContentLoadResult<T> Load<T>(ContentLoadRequest request)
        {
            var map = Mapper(typeof(T));
            if (map == null)
                return ContentLoadResult<T>.InvalidContent(request.SourceLabel, "$", "Use a supported content type.");

            var parsed = ContentJsonReader.Read(request);
            if (!parsed.TryGetValue(out var document))
                return ContentLoadResult<T>.InvalidContent(parsed.SourceLabel, parsed.FieldLocation, parsed.Message);

            try
            {
                return ContentLoadResult<T>.Success((T)map(new ContentMappingInput(document.Root)));
            }
            catch (ContentMappingException error)
            {
                return ContentLoadResult<T>.InvalidContent(request.SourceLabel, error.FieldLocation, error.Message);
            }
        }

        private static Func<ContentMappingInput, object> Mapper(Type type)
        {
            if (type == typeof(EnemyDefinition)) return EnemyDto.Map;
            if (type == typeof(SkillDefinition)) return SkillDto.Map;
            if (type == typeof(BalanceSettings)) return BalanceDto.Map;
            if (type == typeof(RoomTemplateDefinition)) return RoomDto.Map;
            if (type == typeof(TowerDefinition)) return TowerDto.Map;
            if (type == typeof(BossDefinition)) return BossDto.Map;
            if (type == typeof(EconomyBalance)) return EconomyDto.Map;
            return null;
        }
    }
    internal sealed class ContentMappingException : Exception
    {
        internal string FieldLocation { get; }
        internal ContentMappingException(string path, string message) : base(message) => FieldLocation = path;
    }
}

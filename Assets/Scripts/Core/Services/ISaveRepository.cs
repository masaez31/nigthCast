namespace NightCast.Core.Services
{
    /// <summary>
    /// Abstraccion de persistencia para desacoplar Core de File I/O y UnityEngine.JsonUtility.
    /// </summary>
    public interface ISaveRepository
    {
        bool Exists();
        bool TryLoad(out PlayerState state);
        void Save(PlayerState state);
        void Delete();
    }
}

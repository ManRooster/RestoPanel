using RestoPanel.Core;

namespace RestoPanel.Interfaces;

public interface IRestaurantStore
{
    RestaurantState Load();
    void Save(RestaurantState state, int expectedVersion);
    void Backup(string destination);
}

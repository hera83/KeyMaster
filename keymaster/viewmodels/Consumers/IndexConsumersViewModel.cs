namespace keymaster.ViewModels.Consumers;

/// <summary>Forbrugere: systemer og personer, der anvender servicernes nøgler.</summary>
public class IndexConsumersViewModel
{
    public List<ConsumerListItemViewModel> Items { get; set; } = [];
    public bool CanManage { get; set; }
}

namespace TradeSystem.Models;
public class TradeSession
{
    public int TradeId { get; }
    public string[] Players { get; }
    public List<Item> MyOffer { get; }
    public List<Item> PartnerOffer { get; }
    public int MyGoldOffer { get; set; }
    public int PartnerGoldOffer { get; set; }
    public User User { get; }
    public User Partner { get; }

    public TradeSession(int tradeId, User user, User partner)
    {
        TradeId = tradeId;
        User = user;
        Partner = partner;
        MyOffer = new List<Item>();
        PartnerOffer = new List<Item>();
    }
}

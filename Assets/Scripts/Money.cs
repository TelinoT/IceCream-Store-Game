// How money is written everywhere in the game: the number with a little coin behind it
public static class Money
{
    public const string Coin = "<sprite=\"Coin\" index=0>";

    public static string Text(int amount) => amount + " " + Coin;

    // For price tags, with the coin first
    public static string Price(int amount) => Coin + " " + amount;
}

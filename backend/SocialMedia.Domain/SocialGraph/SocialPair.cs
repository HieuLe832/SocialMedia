namespace SocialMedia.Domain.SocialGraph;

public static class SocialPair
{
    public static (Guid First, Guid Second) Order(Guid left, Guid right) =>
        string.CompareOrdinal(left.ToString("N"), right.ToString("N")) < 0 ? (left, right) : (right, left);
}

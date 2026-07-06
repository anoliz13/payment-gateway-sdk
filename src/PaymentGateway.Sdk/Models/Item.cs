namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// An item or product line in a transaction.
    /// </summary>
    public class Item
    {
        /// <summary>Item identifier (SKU or product code).</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Display name of the item.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Price per unit in the smallest currency unit (e.g., IDR 10000 = Rp 10.000).</summary>
        public long Price { get; set; }

        /// <summary>Quantity of this item.</summary>
        public int Quantity { get; set; } = 1;

        /// <summary>Category of the item (optional).</summary>
        public string? Category { get; set; }
    }
}

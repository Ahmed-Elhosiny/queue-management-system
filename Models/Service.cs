namespace QueueSystem.Models;

// A queue service the customer picks on the touch screen, e.g. "صراف" or "فتح حساب".
public class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    // Short Latin prefix printed on the ticket, e.g. "A-001". Latin avoids
    // Arabic font problems on thermal printers. Changeable from the admin page.
    public string Prefix { get; set; } = "A";
    public bool IsActive { get; set; } = true;
}

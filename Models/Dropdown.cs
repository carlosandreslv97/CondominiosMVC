namespace CondominiosMVC.Models
{
    public class DropdownBase
    {
        public string value { get; set; }
    }

    public class Dropdown : DropdownBase
    {
        public string id { get; set; }
    }

    public class DropdownInt : DropdownBase
    {
        public int id { get; set; }
    }
}
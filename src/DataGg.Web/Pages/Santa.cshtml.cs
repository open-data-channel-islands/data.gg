using DataGg.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace DataGg.Web.Pages
{
    /// <summary>The Santa radar at /Santa, and its practice run at /Santa/Demo.</summary>
    public class SantaModel : BreadcrumPageModel
    {
        /// <summary>True at /Santa/Demo, where the night is played through in a couple of minutes.</summary>
        public bool Demo { get; private set; }

        public IActionResult OnGet(string mode)
        {
            if (!string.IsNullOrEmpty(mode) && !string.Equals(mode, "demo", System.StringComparison.OrdinalIgnoreCase))
                return NotFound();

            Demo = !string.IsNullOrEmpty(mode);
            if (Demo)
            {
                Breadcrums.Add(new Breadcrum("Santa radar", "/Santa"));
                Breadcrums.Add(new Breadcrum("Quick run", string.Empty));
            }
            else
            {
                Breadcrums.Add(new Breadcrum("Santa radar", string.Empty));
            }

            return Page();
        }
    }
}

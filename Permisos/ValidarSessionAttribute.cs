using System.Web;
using System.Web.Mvc;

namespace CondominiosMVC.Permisos
{
    
    public class ValidarSessionAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (HttpContext.Current.Session["idPersona"] == null)
            {
                filterContext.Result = new RedirectResult("~/Authentication/Index");
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }
}
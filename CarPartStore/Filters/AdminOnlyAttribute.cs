using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CarPartsStore.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class AdminOnlyAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // التحقق مما إذا كان الـ Action يحتوي على AllowAnonymous
            var allowAnonymous = context.ActionDescriptor.EndpointMetadata
                .Any(em => em.GetType() == typeof(AllowAnonymousAttribute) ||
                          (em as Attribute)?.GetType().Name == "AllowAnonymousAttribute");

            if (allowAnonymous)
            {
                base.OnActionExecuting(context);
                return;
            }

            var isAdmin = context.HttpContext.Session.GetString("IsAdmin") == "true";

            if (!isAdmin)
            {
                // التحقق مما إذا كان المستخدم يحاول الوصول لـ Login
                var actionName = context.ActionDescriptor.RouteValues["action"];
                var controllerName = context.ActionDescriptor.RouteValues["controller"];

                if (!(controllerName.Equals("Admin", StringComparison.OrdinalIgnoreCase) &&
                      actionName.Equals("Login", StringComparison.OrdinalIgnoreCase)))
                {
                    context.Result = new RedirectToActionResult("Login", "Admin", null);
                }
            }

            base.OnActionExecuting(context);
        }
    }
}
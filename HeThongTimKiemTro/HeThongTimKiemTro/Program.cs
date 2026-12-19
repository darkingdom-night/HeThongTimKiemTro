using Microsoft.AspNetCore.Authentication;
using HeThongTimKiemTro.Data;
using HeThongTimKiemTro.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;
using System.Data.Common;

var builder=WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<PriceModel>();
builder.Services.AddSingleton<ChatIntentModel>();
builder.Services.AddSingleton<ChatbotService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
    o.Cookie.Name="HeThongTimKiemTro.Auth";o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Strict;
    o.Cookie.SecurePolicy=CookieSecurePolicy.SameAsRequest;o.ExpireTimeSpan=TimeSpan.FromHours(8);
    o.Events.OnRedirectToLogin=c=>{c.Response.StatusCode=401;return Task.CompletedTask;};
    o.Events.OnRedirectToAccessDenied=c=>{c.Response.StatusCode=403;return Task.CompletedTask;};
    o.Events.OnValidatePrincipal=async c=>{
        var id=c.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var db=c.HttpContext.RequestServices.GetRequiredService<Database>();
        var row=db.One("SELECT vaiTro,trangThai FROM TaiKhoan WHERE maTaiKhoan=?",id);
        if(row is null || Convert.ToString(row["trangThai"])!="HoatDong" || !c.Principal!.IsInRole(Convert.ToString(row["vaiTro"])!)){
            c.RejectPrincipal();await c.HttpContext.SignOutAsync();
        }
    };
});
builder.Services.AddAuthorization();
var app=builder.Build();
var db=app.Services.GetRequiredService<Database>();
SeedData.Initialize(db,builder.Configuration.GetValue("SeedDemo",true));
app.UseExceptionHandler(e=>e.Run(async context=>{
    var ex=context.Features.Get<IExceptionHandlerFeature>()?.Error;
    context.Response.StatusCode=ex is ApiFault fault?fault.Status:ex is DbException?409:500;
    await context.Response.WriteAsJsonAsync(new {message=ex is ApiFault?ex.Message:ex is DbException?"Dữ liệu trùng, không hợp lệ hoặc còn liên kết.":"Lỗi hệ thống. Xem log Visual Studio."});
}));
app.Use(async (c,next)=>{
    c.Response.Headers["X-Content-Type-Options"]="nosniff";
    // Reject cross-site state changes. Swagger and the JS frontend are same-origin.
    if(c.Request.Path.StartsWithSegments("/api") && !HttpMethods.IsGet(c.Request.Method) && !HttpMethods.IsHead(c.Request.Method)){
        var origin=c.Request.Headers.Origin.ToString();
        if(origin.Length>0 && (!Uri.TryCreate(origin,UriKind.Absolute,out var u)||u.Authority!=c.Request.Host.Value||u.Scheme!=c.Request.Scheme)){
            c.Response.StatusCode=403;await c.Response.WriteAsJsonAsync(new {message="Yêu cầu khác nguồn bị từ chối."});return;
        }
    }
    await next();
});
// Swagger / REST API docs: Admin only (cookie auth runs here manually because UseAuthentication comes later).
app.Use(async (c,next)=>{
    if(c.Request.Path.StartsWithSegments("/swagger")){
        var r=await c.AuthenticateAsync();
        if(!r.Succeeded || r.Principal is null || !r.Principal.IsInRole("Admin")){
            c.Response.StatusCode=r.Succeeded?403:401;
            await c.Response.WriteAsJsonAsync(new {message="Chỉ quản trị viên được xem tài liệu REST API."});return;
        }
    }
    await next();
});
app.UseSwagger();
app.UseSwaggerUI();
// Serve the independent frontend before MVC routing, including root /.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions{OnPrepareResponse=ctx=>{
    // Always revalidate HTML/JS/CSS so browsers never keep an old app.js.
    ctx.Context.Response.Headers["Cache-Control"]="no-cache, must-revalidate";
}});
app.UseRouting();
app.UseAuthentication();app.UseAuthorization();
Api.Map(app);
// Preserve the original Home controller and Razor views for old links.
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

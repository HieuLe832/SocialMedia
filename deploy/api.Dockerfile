FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:75e4e163eab3277548a21815b44d3ac4aef3ecfd86150ab7543ba9074555dc2e AS build
WORKDIR /source
COPY backend/SocialMedia.Domain/SocialMedia.Domain.csproj backend/SocialMedia.Domain/
COPY backend/SocialMedia.Application/SocialMedia.Application.csproj backend/SocialMedia.Application/
COPY backend/SocialMedia.Infrastructure/SocialMedia.Infrastructure.csproj backend/SocialMedia.Infrastructure/
COPY backend/SocialMedia.Api/SocialMedia.Api.csproj backend/SocialMedia.Api/
RUN dotnet restore backend/SocialMedia.Api/SocialMedia.Api.csproj
COPY backend/ backend/
RUN dotnet publish backend/SocialMedia.Api/SocialMedia.Api.csproj -c Release --no-restore -o /publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:e83845da0084bbd5e7ec2caf16a003804bfe8758096e83bb6490e3b4081f432b
WORKDIR /app
COPY --from=build /publish .
RUN mkdir -p /app/uploads/avatars && chown -R app:app /app/uploads
USER app
EXPOSE 8080 8081
ENTRYPOINT ["dotnet", "SocialMedia.Api.dll"]

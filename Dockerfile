FROM mcr.microsoft.com/dotnet/sdk:3.1 AS build-env
WORKDIR /app

COPY CloudProject/CloudProject.csproj CloudProject/
RUN dotnet restore CloudProject/CloudProject.csproj

COPY . ./
RUN dotnet publish CloudProject -c Release -o out
 
FROM mcr.microsoft.com/dotnet/aspnet:3.1
WORKDIR /app
EXPOSE 80
COPY --from=build-env /app/out .
ENTRYPOINT ["dotnet", "CloudProject.dll"]
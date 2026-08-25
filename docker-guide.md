# Guia Docker - gke_app

## 1. Build da imagem

```bash
docker build -t minha-api:latest .
```

## 2. Rodar o container na porta 8080

```bash
docker run -d -p 8080:8080 --name minha-api minha-api:latest
```

- `-d` roda em background
- `-p 8080:8080` mapeia a porta 8080 do host para a 8080 do container
- `--name minha-api` nome fixo para facilitar os próximos comandos

## 3. Testar

```bash
curl http://localhost:8080/WeatherForecast
```

Ou abra `http://localhost:8080/WeatherForecast` no navegador.

> `http://localhost:8080/` sozinho dá 404 — normal, não existe rota na raiz.
> `/swagger` também dá 404 no container, pois só é habilitado quando `ASPNETCORE_ENVIRONMENT=Development` (ver `Program.cs`, o container roda em `Production`).

## 4. Comandos úteis

```bash
docker logs minha-api        # ver logs do container
docker ps                    # ver containers rodando
docker ps -a                 # ver todos, incluindo parados/travados
docker rm -f minha-api       # parar e remover o container
docker rmi minha-api:latest  # remover a imagem
```

## 5. Se der erro "port is already allocated"

Geralmente é um container antigo travado em estado `Created` (tentativa anterior que falhou ao iniciar) segurando a porta. Resolva assim:

```bash
docker rm -f minha-api
docker run -d -p 8080:8080 --name minha-api minha-api:latest
```

Se persistir, liste todos os containers e remova qualquer um travado:

```bash
docker ps -a
docker rm -f <nome-do-container>
```

## 6. Rebuild do zero

```bash
docker rm -f minha-api
docker rmi minha-api:latest
docker build -t minha-api:latest .
docker run -d -p 8080:8080 --name minha-api minha-api:latest
```

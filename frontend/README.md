# Frontend · SGPE

React + TypeScript + Vite. Estructura por features en `src/` (ver [docs/ARQUITECTURA.md](../docs/ARQUITECTURA.md)).

```bash
npm install
npm run dev     # http://localhost:5173 (proxy /api → http://localhost:5224)
npm run lint
npm run build   # salida en dist/, que el Dockerfile copia a wwwroot de la API
```

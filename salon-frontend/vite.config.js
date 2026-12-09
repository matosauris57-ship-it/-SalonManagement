import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

function publicSalonSite() {
    const rewrite = (req, _res, next) => {
        const raw = req.url ?? '';
        const q = raw.indexOf('?');
        const path = q === -1 ? raw : raw.slice(0, q);
        const search = q === -1 ? '' : raw.slice(q);
        if (path === '/' || path === '') req.url = '/ive-beauty.html' + search;
        next();
    };
    return {
        name: 'public-salon-site',
        configureServer(server) {
            server.middlewares.use(rewrite);
        },
        configurePreviewServer(server) {
            server.middlewares.use(rewrite);
        },
    };
}

// https://vite.dev/config/
export default defineConfig({
    plugins: [publicSalonSite(), react()],
    server: {
        port: 5173,
        strictPort: true,
        proxy: {
            "/api": {
                target: "https://localhost:7001",
                changeOrigin: true,
                secure: false,
            },
        },
    },
});

# Carteiro do Pipa Verso (e-mails de código). Imagem oficial do Node com versão fixa; nodemailer travado no package-lock.
FROM node:22.23.5-alpine3.24
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --omit=dev --ignore-scripts && npm cache clean --force
COPY carteiro.js ./
USER node
EXPOSE 8025
CMD ["node", "carteiro.js"]

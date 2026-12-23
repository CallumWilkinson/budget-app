FROM nginx:1-alpine
# The base image can lag behind Alpine's security fixes, which the Trivy scan refuses.
RUN apk upgrade --no-cache
COPY nginx.conf /etc/nginx/conf.d/default.conf

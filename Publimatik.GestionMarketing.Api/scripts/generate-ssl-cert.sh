#!/bin/bash
# Generate self-signed SSL certificates for development

# Create directory if it doesn't exist
mkdir -p nginx/ssl

# Define variables
CERT_FILE="nginx/ssl/publimatik.crt"
KEY_FILE="nginx/ssl/publimatik.key"
DAYS_VALID=365
SUBJECT="/C=FR/ST=Ile-de-France/L=Paris/O=Publimatik/OU=Development/CN=publimatik.local"

echo "?? Generating self-signed SSL certificates for development..."
echo "This certificate will be valid for $DAYS_VALID days"

# Generate private key and certificate
openssl req -x509 -nodes -days $DAYS_VALID -newkey rsa:2048 \
  -keyout "$KEY_FILE" -out "$CERT_FILE" \
  -subj "$SUBJECT" -addext "subjectAltName=DNS:publimatik.local,DNS:localhost,IP:127.0.0.1"

# Check if the generation was successful
if [ -f "$CERT_FILE" ] && [ -f "$KEY_FILE" ]; then
  echo "? SSL certificates generated successfully:"
  echo "Certificate: $CERT_FILE"
  echo "Private Key: $KEY_FILE"
  
  # Set proper permissions
  chmod 644 "$CERT_FILE"
  chmod 600 "$KEY_FILE"
  
  echo "?? Certificate Details:"
  openssl x509 -in "$CERT_FILE" -noout -text | grep -E 'Subject:|Issuer:|Not Before:|Not After :|DNS:'
else
  echo "? Failed to generate SSL certificates"
  exit 1
fi

echo "?? NOTE: This is a self-signed certificate for development only."
echo "      Browsers will show a security warning that you can safely ignore in development."
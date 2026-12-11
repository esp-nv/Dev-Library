[⬅️ Предишна: 01-02. C# Имплементация](01-02-Object-Storage-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-04. Java Имплементация](01-04-Object-Storage-Java.md)

---

# 🟡 01-03. JavaScript / Node.js Имплементация (`@aws-sdk/client-s3` & `@azure/storage-blob`)

## 1. Инсталация
```bash
npm install @aws-sdk/client-s3 @aws-sdk/s3-request-presigner @azure/storage-blob @azure/identity
```

---

## 2. 🟠 Amazon S3 с AWS SDK v3 (`@aws-sdk/client-s3`)
```javascript
import { S3Client, PutObjectCommand, GetObjectCommand } from "@aws-sdk/client-s3";
import { getSignedUrl } from "@aws-sdk/s3-request-presigner";

const s3Client = new S3Client({ region: "eu-central-1" });

export async function uploadObject(bucket, key, bodyBufferOrStream, contentType) {
  await s3Client.send(
    new PutObjectCommand({
      Bucket: bucket,
      Key: key,
      Body: bodyBufferOrStream,
      ContentType: contentType,
    })
  );
}

export async function downloadObjectAsString(bucket, key) {
  const response = await s3Client.send(
    new GetObjectCommand({ Bucket: bucket, Key: key })
  );
  // AWS SDK v3 има вграден helper transformToString() / transformToByteArray()
  return await response.Body.transformToString();
}

export async function createPresignedUrl(bucket, key, expiresInSec = 900) {
  const command = new GetObjectCommand({ Bucket: bucket, Key: key });
  return await getSignedUrl(s3Client, command, { expiresIn: expiresInSec });
}
```

---

## 3. 🔵 Azure Blob Storage с `@azure/storage-blob`
```javascript
import { DefaultAzureCredential } from "@azure/identity";
import {
  BlobServiceClient,
  BlobSASPermissions,
  generateBlobSASQueryParameters,
} from "@azure/storage-blob";

const accountName = "stdevlibraryprod";
const accountUrl = `https://${accountName}.blob.core.windows.net`;
const blobServiceClient = new BlobServiceClient(accountUrl, new DefaultAzureCredential());

export async function uploadBlob(containerName, blobName, buffer, contentType) {
  const blockBlobClient = blobServiceClient
    .getContainerClient(containerName)
    .getBlockBlobClient(blobName);

  await blockBlobClient.uploadData(buffer, {
    blobHTTPHeaders: { blobContentType: contentType },
  });
}

export async function downloadBlobBuffer(containerName, blobName) {
  const blobClient = blobServiceClient
    .getContainerClient(containerName)
    .getBlobClient(blobName);

  return await blobClient.downloadToBuffer();
}

export async function createUserDelegationSasUrl(containerName, blobName, minutes = 15) {
  const startsOn = new Date();
  const expiresOn = new Date(startsOn.getTime() + minutes * 60 * 1000);

  const userDelegationKey = await blobServiceClient.getUserDelegationKey(startsOn, expiresOn);
  const sasToken = generateBlobSASQueryParameters(
    {
      containerName,
      blobName,
      permissions: BlobSASPermissions.parse("r"),
      startsOn,
      expiresOn,
    },
    userDelegationKey,
    accountName
  ).toString();

  return `${accountUrl}/${containerName}/${blobName}?${sasToken}`;
}
```

---

## 4. JavaScript Cheat Sheet

| Операция | 🟠 `@aws-sdk/client-s3` (v3) | 🔵 `@azure/storage-blob` |
| :--- | :--- | :--- |
| **Патърн** | `await s3.send(new XxxCommand({...}))` | `await blobClient.xxx(...)` |
| **Качване** | `PutObjectCommand` | `blockBlobClient.uploadData(buf, opts)` |
| **Сваляне** | `res.Body.transformToByteArray()` | `blobClient.downloadToBuffer()` |
| **Изтриване** | `DeleteObjectCommand` | `blobClient.deleteIfExists()` |

---

[⬅️ Предишна: 01-02. C# Имплементация](01-02-Object-Storage-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-04. Java Имплементация](01-04-Object-Storage-Java.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
